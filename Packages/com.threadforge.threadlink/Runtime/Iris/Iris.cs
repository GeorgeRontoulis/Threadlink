namespace Threadforge.Threadlink
{
    using Cysharp.Threading.Tasks;
    using System;
    using System.Threading;
    using UnityEngine;

    /// <summary>
    /// Iris: typed events for the session. Synchronous events, awaited events, single-responder requests and frame
    /// callbacks, with no MonoBehaviour or host required.
    /// </summary>
    /// <remarks>
    /// Use Iris from the main thread; workers queue events with <see cref="TryPost{T}"/>, delivered at the next Update.
    /// Passing an owner ties a subscription to that object: it ends when the object is destroyed.
    /// </remarks>
    public sealed class Iris : ThreadlinkSubsystem<Iris>
    {
        private EventBus bus;
        private AsyncEventBus awaited;
        private bool ownsFrames;
        private bool updating;
        private int externalDrivers;

        internal EventBus Bus => bus;

        internal AsyncEventBus AwaitedBus => awaited;

        /// <inheritdoc />
        protected override void OnSubsystemBoot()
        {
            bus = new EventBus();
            awaited = new AsyncEventBus();
            bus.ObserverFailed = Debug.LogException;
            // One frame pump serves whichever session is current; a test session inside Play mode reuses it.
            ownsFrames = Application.isPlaying && !IrisFrames.Installed;
            if (ownsFrames)
                IrisFrames.Install();
        }

        /// <inheritdoc />
        protected override void OnSubsystemShutdown()
        {
            if (ownsFrames && IrisFrames.Installed)
                IrisFrames.Uninstall();
            try
            {
                awaited?.Dispose();
            }
            finally
            {
                bus?.Dispose();
            }
        }

        /// <inheritdoc />
        public override void Report(MonitorReport report)
        {
            long failures = bus.ObserverFailures;
            report.Summary(failures > 0 ? failures + " listener failures" : "Ready", failures > 0);
            if (!report.Detailed)
                return;
            report.Section("Delivery");
            report.Field("Queued posts", bus.QueueDepth);
            report.Field("Rejected posts", bus.RejectedPosts, bus.RejectedPosts > 0 ? MonitorTone.Caution : MonitorTone.Muted);
            report.Field("Listener failures", failures, failures > 0 ? MonitorTone.Bad : MonitorTone.Muted);
            report.Field("Frame callbacks", externalDrivers > 0 ? "Driven externally" : IrisFrames.Installed ? "Installed" : "Not installed", IrisFrames.Installed || externalDrivers > 0 ? MonitorTone.Good : MonitorTone.Muted);
        }

        /// <summary>Calls <paramref name="callback"/> for every <typeparamref name="T"/> published, until the token is disposed.</summary>
        public static SubscriptionToken Subscribe<T>(Action<T> callback) => Instance.bus.Subscribe(callback);

        /// <summary>Calls <paramref name="callback"/> for every <typeparamref name="T"/> published, until <paramref name="owner"/> is destroyed or the token is disposed.</summary>
        public static SubscriptionToken Subscribe<T>(MonoBehaviour owner, Action<T> callback) => Own(owner, Instance.bus.Subscribe(callback));

        /// <summary>
        /// Calls <paramref name="callback"/> with <paramref name="owner"/> for every <typeparamref name="T"/> published, until
        /// <paramref name="owner"/> is destroyed or the token is disposed. Pass a static lambda, such as
        /// <c>static (self, e) => self.Handle(e)</c>: the compiler caches it, so subscribing allocates nothing on the
        /// caller's side, where a method group would allocate a delegate every time.
        /// </summary>
        public static SubscriptionToken Subscribe<TOwner, T>(TOwner owner, Action<TOwner, T> callback)
            where TOwner : MonoBehaviour
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));
            return Own(owner, Instance.bus.Subscribe<T>(value => callback(owner, value)));
        }

        /// <summary>Delivers <paramref name="value"/> to every listener now, in subscription order. A listener that throws is
        /// logged and the others still run.</summary>
        public static void Publish<T>(T value) => Instance.bus.PublishIsolated(value);

        /// <summary>
        /// Publishes when Iris is available, as <see cref="Publish{T}"/> does; false when it is not, such as in a test session
        /// without Iris. Framework events use it.
        /// </summary>
        public static bool TryPublish<T>(T value)
        {
            if (!TryGetSingleton(out var iris))
                return false;
            iris.bus.PublishIsolated(value);
            return true;
        }

        /// <summary>Queues an event from any thread for delivery at the next Update. False when the queue is full or Iris is not linked.</summary>
        public static bool TryPost<T>(T value) => TryGetSingleton(out var iris) && iris.bus.TryPost(value);

        /// <summary>Number of synchronous listeners for <typeparamref name="T"/>.</summary>
        public static int ListenerCount<T>() => Instance.bus.ListenerCount<T>();

        /// <summary>Registers an awaited listener for <typeparamref name="T"/>.</summary>
        public static AsyncSubscription SubscribeAsync<T>(Func<T, CancellationToken, UniTask> listener) => Instance.awaited.Subscribe(listener);

        /// <summary>Registers an awaited listener for <typeparamref name="T"/> until <paramref name="owner"/> is destroyed.</summary>
        public static AsyncSubscription SubscribeAsync<T>(MonoBehaviour owner, Func<T, CancellationToken, UniTask> listener)
        {
            var subscription = Instance.awaited.Subscribe(listener);
            Own(owner, subscription);
            return subscription;
        }

        /// <summary>Awaits every awaited listener of <typeparamref name="T"/>, one after another in subscription order.</summary>
        public static UniTask PublishAsync<T>(T value, CancellationToken token = default) => Instance.awaited.PublishAsync(value, token);

        /// <summary>Starts every awaited listener of <typeparamref name="T"/> at once and awaits them all.</summary>
        public static UniTask PublishConcurrentAsync<T>(T value, CancellationToken token = default) => Instance.awaited.PublishConcurrentAsync(value, token);

        /// <summary>Answers requests of <typeparamref name="TRequest"/>. Only one responder may exist per request and response pair.</summary>
        public static IDisposable Respond<TRequest, TResponse>(Func<TRequest, CancellationToken, UniTask<TResponse>> responder) =>
            Instance.awaited.Respond(responder);

        /// <summary>Answers requests of <typeparamref name="TRequest"/> until <paramref name="owner"/> is destroyed.</summary>
        public static IDisposable Respond<TRequest, TResponse>(MonoBehaviour owner, Func<TRequest, CancellationToken, UniTask<TResponse>> responder) =>
            Own(owner, Instance.awaited.Respond(responder));

        /// <summary>Awaits the responder of <typeparamref name="TRequest"/>. Throws <see cref="NoResponderException"/> when there is none.</summary>
        public static UniTask<TResponse> RequestAsync<TRequest, TResponse>(TRequest request, CancellationToken token = default) =>
            Instance.awaited.RequestAsync<TRequest, TResponse>(request, token);

        /// <summary>Whether another driver publishes the frames, through <see cref="DriveFramesExternally"/>.</summary>
        public static bool FramesAreExternal => Instance.externalDrivers > 0;

        /// <summary>
        /// Stops Iris's own frame markers, so another simulation (a deterministic or networked one) decides when frames
        /// happen and publishes them with <see cref="RunUpdate(float)"/>, <see cref="RunFixedUpdate"/> and <see cref="RunLateUpdate"/>.
        /// Dispose the result to give the frames back to Iris. Frame callbacks and frame events work the same either way.
        /// </summary>
        public static IDisposable DriveFramesExternally()
        {
            var iris = Instance;
            if (iris.externalDrivers++ == 0 && iris.ownsFrames && IrisFrames.Installed)
                IrisFrames.Uninstall();
            return new ExternalDriver(iris);
        }

        /// <summary>Publishes an Update frame: posted events, then <see cref="UpdateFrame"/>. Only while frames are external.</summary>
        public static void RunUpdate(float deltaTime) => RunUpdate(deltaTime, deltaTime);

        /// <summary>Publishes an external Update with independent game and real deltas, both in seconds.</summary>
        public static void RunUpdate(float deltaTime, float unscaledDeltaTime) =>
            External().DriveUpdate(deltaTime, unscaledDeltaTime);

        internal void DriveUpdate(float deltaTime, float unscaledDeltaTime)
        {
            // Drain and publish form one Update. Nested drivers cannot overtake the posted events
            // or count an extra frame of playtime inside a simulation listener.
            if (updating)
                return;
            updating = true;
            try
            {
                bus.DrainPosted();
                if (ReferenceEquals(Linked, this) && State == SubsystemState.Ready)
                    bus.PublishIsolated(new UpdateFrame(deltaTime, unscaledDeltaTime));
            }
            finally
            {
                updating = false;
            }
        }

        /// <summary>Publishes a <see cref="FixedFrame"/>. Only while frames are external.</summary>
        public static void RunFixedUpdate(float deltaTime) => External().bus.PublishIsolated(new FixedFrame(deltaTime));

        /// <summary>Publishes a <see cref="LateFrame"/>. Only while frames are external.</summary>
        public static void RunLateUpdate(float deltaTime) => External().bus.PublishIsolated(new LateFrame(deltaTime));

        private static Iris External()
        {
            var iris = Instance;
            if (iris.externalDrivers == 0)
                throw new InvalidOperationException("Iris publishes frames itself. Call Iris.DriveFramesExternally() first.");
            return iris;
        }

        private sealed class ExternalDriver : IDisposable
        {
            private Iris iris;

            internal ExternalDriver(Iris iris) => this.iris = iris;

            public void Dispose()
            {
                var owner = iris;
                iris = null;
                if (owner == null || owner.State == SubsystemState.ShutDown || owner.externalDrivers == 0)
                    return;
                if (--owner.externalDrivers == 0 && owner.ownsFrames && !IrisFrames.Installed)
                    IrisFrames.Install();
            }
        }

        /// <summary>Calls <paramref name="callback"/> with the frame's delta time after every MonoBehaviour Update.</summary>
        public static SubscriptionToken OnUpdate(MonoBehaviour owner, Action<float> callback)
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));
            return Own(owner, Instance.bus.Subscribe<UpdateFrame>(frame => callback(frame.DeltaTime)));
        }

        /// <summary>Calls <paramref name="callback"/> with the fixed step after every MonoBehaviour FixedUpdate.</summary>
        public static SubscriptionToken OnFixedUpdate(MonoBehaviour owner, Action<float> callback)
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));
            return Own(owner, Instance.bus.Subscribe<FixedFrame>(frame => callback(frame.DeltaTime)));
        }

        /// <summary>Calls <paramref name="callback"/> with the frame's delta time after every MonoBehaviour LateUpdate.</summary>
        public static SubscriptionToken OnLateUpdate(MonoBehaviour owner, Action<float> callback)
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));
            return Own(owner, Instance.bus.Subscribe<LateFrame>(frame => callback(frame.DeltaTime)));
        }

        /// <summary>
        /// Calls <paramref name="callback"/> with <paramref name="owner"/> and the frame's delta time after every MonoBehaviour
        /// Update. Pass a static lambda, such as <c>static (self, dt) => self.Tick(dt)</c>, so subscribing allocates nothing
        /// on the caller's side. Frames never allocate.
        /// </summary>
        public static SubscriptionToken OnUpdate<TOwner>(TOwner owner, Action<TOwner, float> callback)
            where TOwner : MonoBehaviour
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));
            return Own(owner, Instance.bus.Subscribe<UpdateFrame>(frame => callback(owner, frame.DeltaTime)));
        }

        /// <summary>As <see cref="OnUpdate{TOwner}"/>, after every MonoBehaviour FixedUpdate with the fixed step.</summary>
        public static SubscriptionToken OnFixedUpdate<TOwner>(TOwner owner, Action<TOwner, float> callback)
            where TOwner : MonoBehaviour
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));
            return Own(owner, Instance.bus.Subscribe<FixedFrame>(frame => callback(owner, frame.DeltaTime)));
        }

        /// <summary>As <see cref="OnUpdate{TOwner}"/>, after every MonoBehaviour LateUpdate.</summary>
        public static SubscriptionToken OnLateUpdate<TOwner>(TOwner owner, Action<TOwner, float> callback)
            where TOwner : MonoBehaviour
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));
            return Own(owner, Instance.bus.Subscribe<LateFrame>(frame => callback(owner, frame.DeltaTime)));
        }

        // Ends the subscription when the owner is destroyed. Vault subscriptions use it too.
        internal static TDisposable Own<TDisposable>(MonoBehaviour owner, TDisposable subscription)
            where TDisposable : IDisposable
        {
            if (owner == null)
            {
                subscription.Dispose();
                throw new ArgumentNullException(nameof(owner), "The owner is missing or destroyed.");
            }
            owner.destroyCancellationToken.Register(static state => ((IDisposable)state).Dispose(), subscription);
            return subscription;
        }
    }
}
