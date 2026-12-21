namespace Threadforge.Threadlink
{
    using Cysharp.Threading.Tasks;
    using System;
    using System.Threading;
    using UnityEngine;

    /// <summary>
    /// Covers the screen while Nexus changes scenes: a fade, a loading screen. Nexus closes it before the next scene
    /// loads and opens it once that scene is presented, or once a failed transition has left the current scene on screen.
    /// Install one with <see cref="Nexus.UseCurtain"/>.
    /// </summary>
    public interface ISceneCurtain
    {
        /// <summary>Covers the screen. The transition waits for it before loading the next scene.</summary>
        UniTask CloseAsync(SceneTransitionStarted transition, CancellationToken token);

        /// <summary>Uncovers the screen, after presentation or failure. Nexus does not wait for it to finish.</summary>
        UniTask OpenAsync(CancellationToken token);
    }

    /// <summary>
    /// A full-screen colour fade, drawn above everything with no Canvas, camera or render pipeline dependency. It uses
    /// unscaled time, so it runs while the game is paused. Dispose it to destroy its object.
    /// </summary>
    public sealed class FadeCurtain : ISceneCurtain, IDisposable
    {
        private readonly float closeSeconds;
        private readonly float openSeconds;
        private readonly Color color;
        private FadeCurtainView view;
        private int version;

        /// <summary>A fade to <paramref name="color"/> over <paramref name="closeSeconds"/>, and back over <paramref name="openSeconds"/>.</summary>
        public FadeCurtain(float closeSeconds, float openSeconds, Color color)
        {
            if (closeSeconds < 0f || !float.IsFinite(closeSeconds))
                throw new ArgumentOutOfRangeException(nameof(closeSeconds));
            if (openSeconds < 0f || !float.IsFinite(openSeconds))
                throw new ArgumentOutOfRangeException(nameof(openSeconds));
            this.closeSeconds = closeSeconds;
            this.openSeconds = openSeconds;
            this.color = color;
        }

        /// <summary>A black fade taking <paramref name="seconds"/> each way.</summary>
        public FadeCurtain(float seconds = 0.35f)
            : this(seconds, seconds, Color.black) { }

        /// <summary>How much of the screen is covered, from 0 (clear) to 1 (covered).</summary>
        public float Coverage => view != null ? view.Coverage : 0f;

        /// <inheritdoc />
        public UniTask CloseAsync(SceneTransitionStarted transition, CancellationToken token) => FadeAsync(1f, closeSeconds, token);

        /// <inheritdoc />
        public UniTask OpenAsync(CancellationToken token) => FadeAsync(0f, openSeconds, token);

        /// <inheritdoc />
        public void Dispose()
        {
            version++;
            if (view != null)
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(view.gameObject);
                else
                    UnityEngine.Object.DestroyImmediate(view.gameObject);
            }
            view = null;
        }

        // A newer fade takes over from an older one; the older one returns without touching the coverage.
        private async UniTask FadeAsync(float target, float seconds, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            int fade = ++version;
            var current = View();
            float start = current.Coverage;
            float duration = seconds * Mathf.Abs(target - start);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                current.Coverage = Mathf.Lerp(start, target, elapsed / duration);
                await UniTask.Yield(PlayerLoopTiming.Update, token);
                if (fade != version || current == null)
                    return;
                elapsed += Time.unscaledDeltaTime;
            }
            current.Coverage = target;
        }

        private FadeCurtainView View()
        {
            if (view != null)
                return view;
            var host = new GameObject(nameof(FadeCurtain)) { hideFlags = HideFlags.HideAndDontSave };
            if (Application.isPlaying)
                UnityEngine.Object.DontDestroyOnLoad(host);
            view = host.AddComponent<FadeCurtainView>();
            view.Color = color;
            return view;
        }
    }
}
