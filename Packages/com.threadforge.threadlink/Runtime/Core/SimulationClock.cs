namespace Threadforge.Threadlink
{
    using System;
    using UnityEngine;

    /// <summary>A forward step on the session's simulation clock. All times are in seconds.</summary>
    public readonly struct SimulationStep
    {
        /// <summary>Number of delivered steps since session start, including this one.</summary>
        public readonly long Tick;

        /// <summary>Time accumulated across changes of source, including this step.</summary>
        public readonly double Elapsed;

        /// <summary>Positive time since the preceding sample of this source.</summary>
        public readonly float DeltaTime;

        /// <summary>Whether the step came from an external source.</summary>
        public readonly bool IsExternal;

        internal SimulationStep(long tick, double elapsed, float deltaTime, bool isExternal)
        {
            Tick = tick;
            Elapsed = elapsed;
            DeltaTime = deltaTime;
            IsExternal = isExternal;
        }
    }

    /// <summary>Read-only session time. Inject this view into systems that run on the same timeline.</summary>
    public interface ISimulationClock
    {
        /// <summary>Number of delivered steps since session start.</summary>
        long Tick { get; }

        /// <summary>Total simulated seconds since session start.</summary>
        double Elapsed { get; }

        /// <summary>Whether an external source currently owns time, including while it waits for a sample.</summary>
        bool IsExternal { get; }

        /// <summary>Current subscriptions, for diagnostics and lifetime checks.</summary>
        int ListenerCount { get; }

        /// <summary>Receives future steps on the main thread, in registration order. Dispose to disconnect.</summary>
        SubscriptionToken Subscribe(Action<SimulationStep> listener);
    }

    /// <summary>Optional source of absolute simulation time, sampled once per Iris Update on the main thread.</summary>
    public interface ISimulationTimeSource
    {
        /// <summary>
        /// Supplies a finite, nonnegative timestamp. Return false to withhold a sample.
        /// The next successful reading includes any elapsed time since the last accepted reading.
        /// To freeze time during a handoff, rebase the new timestamps to the previous reading.
        /// </summary>
        bool TryGetTime(out double seconds);
    }

    // Only Chronos can advance or close the clock. A private channel prevents ordinary Iris publications
    // from impersonating a time source and reuses Iris's removal, exception and dispatch semantics.
    internal sealed class SimulationClock : ISimulationClock
    {
        private sealed class Connection : IDisposable
        {
            internal readonly ISimulationTimeSource Source;
            private SimulationClock owner;

            internal Connection(SimulationClock owner, ISimulationTimeSource source)
            {
                this.owner = owner;
                Source = source;
            }

            public void Dispose()
            {
                if (owner == null)
                    return;
                owner.CheckThread();
                if (owner.connection == this)
                    owner.connection = null;
                owner = null;
            }
        }

        private readonly EventBus steps = new EventBus { ObserverFailed = Debug.LogException };
        private readonly int thread = Environment.CurrentManagedThreadId;
        private Connection connection;
        private double previous;
        private bool sampling;
        private bool closed;

        public long Tick { get; private set; }
        public double Elapsed { get; private set; }
        public bool IsExternal => connection != null;
        public int ListenerCount => closed ? 0 : steps.ListenerCount<SimulationStep>();

        public SubscriptionToken Subscribe(Action<SimulationStep> listener) =>
            steps.Subscribe(listener);

        internal IDisposable Connect(ISimulationTimeSource source)
        {
            CheckThread();
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (closed)
                throw new ObjectDisposedException(nameof(SimulationClock));
            if (connection != null)
                throw new InvalidOperationException(
                    "Release the current simulation time source before connecting another."
                );
            previous = double.NaN;
            return connection = new Connection(this, source);
        }

        internal void Advance(float localDelta)
        {
            if (closed || sampling)
                return;
            sampling = true;
            try
            {
                var current = connection;
                double delta = localDelta;
                if (current != null)
                {
                    if (
                        !current.Source.TryGetTime(out double seconds)
                        || current != connection
                        || !double.IsFinite(seconds)
                        || seconds < 0
                        || seconds < previous
                    )
                        return;
                    if (double.IsNaN(previous))
                    {
                        previous = seconds;
                        return;
                    }
                    delta = seconds - previous;
                    if (delta > float.MaxValue || (float)delta <= 0)
                        return;
                    previous = seconds;
                }
                else if (localDelta <= 0 || !float.IsFinite(localDelta))
                    return;

                Elapsed += delta;
                steps.PublishIsolated(
                    new SimulationStep(++Tick, Elapsed, (float)delta, current != null)
                );
            }
            finally
            {
                sampling = false;
            }
        }

        internal void Close()
        {
            closed = true;
            connection?.Dispose();
            steps.Dispose();
        }

        private void CheckThread()
        {
            if (Environment.CurrentManagedThreadId != thread)
                throw new InvalidOperationException(
                    "Change the simulation time source on the main thread."
                );
        }
    }
}
