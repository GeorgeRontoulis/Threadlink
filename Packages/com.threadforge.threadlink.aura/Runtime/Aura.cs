namespace Threadforge.Threadlink
{
    using Cysharp.Threading.Tasks;
    using System.Collections.Generic;
    using System.Threading;
    using UnityEngine;
    using UnityEngine.Events;
    using UnityEngine.SceneManagement;

    /// <summary>
    /// Aura: audio for the session. Plays <see cref="AudioCue"/> assets with variations, categories, voice limits and
    /// fades on pooled Unity audio sources, plus one crossfading music channel. No audio component needs to be placed:
    /// Aura also owns the game's one AudioListener (see <see cref="FollowListener"/> and <see cref="DriveListener(Vector3, Quaternion)"/>).
    /// </summary>
    /// <remarks>A rejected voice (category or cue limit) returns null.</remarks>
    public sealed class Aura : ThreadlinkSubsystem<Aura>
    {
        private GameObject host;
        private PlaybackHandle music;
        private AudioCue musicCue;

        private ContentLibrary content;
        private GameObject listenerHost;
        private AuraListener listener;
        private readonly List<AudioListener> disabledListeners = new List<AudioListener>();
        private UnityAction<Scene, LoadSceneMode> sceneLoaded;

        internal AuraEngine Engine { get; private set; }

        /// <summary>The music cue playing on the music channel, if any.</summary>
        public static AudioCue CurrentMusic => Instance.music != null && Instance.music.IsPlaying ? Instance.musicCue : null;

        /// <inheritdoc />
        protected override void OnSubsystemBoot()
        {
            host = new GameObject("Threadlink Aura") { hideFlags = HideFlags.DontSave };
            if (Application.isPlaying)
                Object.DontDestroyOnLoad(host);
            Engine = host.AddComponent<AuraEngine>();
            AuraSettings.Apply(Engine);
            listenerHost = new GameObject("Threadlink Audio Listener", typeof(AudioListener)) { hideFlags = HideFlags.DontSave };
            if (Application.isPlaying)
                Object.DontDestroyOnLoad(listenerHost);
            listener = listenerHost.AddComponent<AuraListener>();
            Engine.UseOwnedListener(listener.Listener);
            sceneLoaded = OnSceneLoaded;
            SceneManager.sceneLoaded += sceneLoaded;
        }

        // Mapped cues load through the content library. Scenes loaded before Aura booted get their listeners checked too.
        /// <inheritdoc />
        protected override void OnSubsystemInit()
        {
            content = ContentLibrary.Instance;
            DisableOtherListeners();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => DisableOtherListeners();

        // Unity hears through one listener. Others (a camera's default one, say) are disabled while Aura runs and enabled
        // again when it shuts down. Edit Mode scenes are left alone.
        private void DisableOtherListeners()
        {
            if (!Application.isPlaying || listener == null)
                return;
            foreach (var other in Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include))
                if (other != listener.Listener && other.enabled)
                {
                    other.enabled = false;
                    disabledListeners.Add(other);
                    Debug.LogWarning(
                        "Aura owns the game's AudioListener, so it disabled the one on '" + other.name
                            + "'. Remove that component; to hear from that object, call Aura.FollowListener with its transform.",
                        other
                    );
                }
        }

        /// <inheritdoc />
        protected override void OnSubsystemDeinit() => content = null;

        /// <inheritdoc />
        protected override void OnSubsystemShutdown()
        {
            music = null;
            musicCue = null;
            SceneManager.sceneLoaded -= sceneLoaded;
            foreach (var other in disabledListeners)
                if (other != null)
                    other.enabled = true;
            disabledListeners.Clear();
            listener = null;
            if (listenerHost != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(listenerHost);
                else
                    Object.DestroyImmediate(listenerHost);
                listenerHost = null;
            }
            if (host == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(host);
            else
                Object.DestroyImmediate(host);
        }

        /// <inheritdoc />
        public override void Report(MonitorReport report)
        {
            report.Summary(Engine.ActiveVoices + " voices");
            if (!report.Detailed)
                return;
            report.Section("Voices");
            report.Field("Playing", Engine.ActiveVoices);
            report.Field("Loading", Engine.LoadingVoices);
            report.Field("Pooled sources", Engine.PooledSources, MonitorTone.Muted);
            report.Field("Rejected", Engine.RejectedVoices, Engine.RejectedVoices > 0 ? MonitorTone.Caution : MonitorTone.Muted);
            report.Field("Stolen", Engine.StolenVoices, MonitorTone.Muted);
            report.Section("Music");
            report.Field("Playing", CurrentMusic != null ? CurrentMusic.name : "—");
            report.Section("Listener");
            report.Field("Following", listener != null && listener.Target != null ? listener.Target.name : "—");
            report.Field("Position", listener != null ? listener.Self.position.ToString("F1") : "—", MonitorTone.Muted);
            report.Field("Active listeners", Engine.ActiveListeners, Engine.ActiveListeners == 1 ? MonitorTone.Good : MonitorTone.Bad);
        }

        /// <summary>Plays a cue without position (2D, or at the listener for 3D cues).</summary>
        public static PlaybackHandle Play(AudioCue cue) => Instance.Engine.Play(cue);

        /// <summary>Plays a cue at a world position.</summary>
        public static PlaybackHandle Play(AudioCue cue, Vector3 position) => Instance.Engine.Play(cue, position);

        /// <summary>Plays a cue that follows <paramref name="emitter"/>; it stops when the emitter is destroyed.</summary>
        public static PlaybackHandle Play(AudioCue cue, Transform emitter) =>
            Instance.Engine.Play(cue, emitter != null ? emitter.position : default, emitter, stopWithEmitter: emitter != null);

        /// <summary>
        /// Plays a cue once, without position (2D, or at the listener for 3D cues), and allocates nothing once warm: use
        /// it for frequent sounds such as footsteps and impacts. There is no handle to stop or await. Returns false
        /// when a voice limit rejects the sound.
        /// </summary>
        public static bool PlayOneShot(AudioCue cue) => Instance.Engine.PlayOneShot(cue);

        /// <summary>Plays a cue once at a world position, allocating nothing once warm. Returns false when rejected.</summary>
        public static bool PlayOneShot(AudioCue cue, Vector3 position) => Instance.Engine.PlayOneShot(cue, position);

        /// <summary>
        /// Plays a cue once, following <paramref name="emitter"/> while it plays (it finishes where the emitter was if the
        /// emitter is destroyed), allocating nothing once warm. Returns false when rejected.
        /// </summary>
        public static bool PlayOneShot(AudioCue cue, Transform emitter) =>
            Instance.Engine.PlayOneShot(cue, emitter != null ? emitter.position : default, emitter);

        /// <summary>Loads a mapped cue (a ContentAssets ID) and plays it; the cue stays loaded while it plays.</summary>
        public static async UniTask<PlaybackHandle> PlayAsync(ContentAssetId cue, CancellationToken token = default) =>
            await Instance.Engine.PlayCueAsync(
                (Instance.content ?? ContentLibrary.Instance).Provider,
                cue.IsAssigned ? new ResourceId<AudioCue>(cue.Identity) : throw new System.ArgumentException("The cue ID is empty.", nameof(cue)),
                token
            );

        /// <summary>Plays <paramref name="cue"/> looping on the music channel, crossfading from the current music.</summary>
        /// <remarks>Playing the cue that is already playing does nothing. Pass null to fade the music out.</remarks>
        public static void PlayMusic(AudioCue cue, float crossfadeSeconds = 1f)
        {
            var aura = Instance;
            if (cue == aura.musicCue && aura.music != null && aura.music.IsPlaying)
                return;
            var previous = CurrentMusic;
            aura.Silence(crossfadeSeconds);
            var next = cue != null ? aura.Engine.Play(cue, loop: true, initialGain: crossfadeSeconds > 0 ? 0 : 1) : null;
            AudioCue playing = null;
            if (next != null)
            {
                if (crossfadeSeconds > 0)
                    _ = next.FadeTo(1, crossfadeSeconds);
                aura.music = next;
                aura.musicCue = playing = cue;
            }
            if (previous != playing)
                Iris.TryPublish(new MusicChanged(previous, playing));
        }

        /// <summary>Fades the music channel out.</summary>
        public static void StopMusic(float fadeSeconds = 1f)
        {
            var aura = Instance;
            var previous = CurrentMusic;
            aura.Silence(fadeSeconds);
            if (previous != null)
                Iris.TryPublish(new MusicChanged(previous, null));
        }

        private void Silence(float fadeSeconds)
        {
            if (music == null)
                return;
            if (fadeSeconds > 0 && music.IsPlaying)
                _ = music.FadeTo(0, fadeSeconds, true);
            else
                music.Stop();
            music = null;
            musicCue = null;
        }

        /// <summary>Sets a category's player volume, from 0 to 1, such as <c>Aura.SetVolume(AudioCategories.Music, 0.8f)</c>.</summary>
        public static void SetVolume(AudioCategory category, float volume)
        {
            Instance.Engine.SetUserVolume(category.Name, volume);
            Iris.TryPublish(new VolumeChanged(category, volume));
        }

        /// <summary>Mutes or unmutes a category.</summary>
        public static void SetMute(AudioCategory category, bool muted)
        {
            Instance.Engine.SetMute(category.Name, muted);
            Iris.TryPublish(new MuteChanged(category, muted));
        }

        /// <summary>Fades a category's player volume. A later fade or <see cref="SetVolume"/> replaces it.</summary>
        /// <remarks><see cref="VolumeChanged"/> is announced when the fade completes; a replaced fade announces nothing.</remarks>
        public static async UniTask FadeVolumeAsync(AudioCategory category, float volume, float seconds)
        {
            await Instance.Engine.FadeCategoryAsync(category.Name, volume, seconds);
            Iris.TryPublish(new VolumeChanged(category, volume));
        }

        /// <summary>Sets how many voices a category may play at once.</summary>
        public static void SetVoiceLimit(AudioCategory category, int voices) => Instance.Engine.SetVoiceLimit(category.Name, voices);

        /// <summary>How much audio zones lower <paramref name="category"/> at the listener now, from 0 (not at all) to 1 (silent).</summary>
        public static float ZoneLowering(AudioCategory category) => Instance.Engine.DuckOf(category.Name);

        /// <summary>The game's one AudioListener, which Aura owns. It lives for the session.</summary>
        public static AudioListener Listener => Instance.listener.Listener;

        /// <summary>The transform the listener follows, or null when it is placed with <see cref="DriveListener(Vector3, Quaternion)"/>.</summary>
        public static Transform ListenerTarget => Instance.listener.Target;

        /// <summary>
        /// Makes the listener take <paramref name="target"/>'s position and rotation every frame, after every other
        /// LateUpdate (so after cameras move), until another target is set or the listener is driven. Pass the camera for
        /// a camera's view, or the player for a third-person game. Null stops following and leaves it where it is.
        /// </summary>
        public static void FollowListener(Transform target)
        {
            var owned = Instance.listener;
            owned.Target = target;
            owned.Follow();
        }

        /// <summary>Places the listener and stops it following a target. Allocation-free, for calling every frame.</summary>
        public static void DriveListener(Vector3 position, Quaternion rotation)
        {
            var owned = Instance.listener;
            owned.Target = null;
            owned.Self.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Moves the listener, keeping its rotation, and stops it following a target.</summary>
        public static void DriveListener(Vector3 position)
        {
            var owned = Instance.listener;
            owned.Target = null;
            owned.Self.position = position;
        }

        /// <summary>Turns the listener, keeping its position, and stops it following a target.</summary>
        public static void DriveListener(Quaternion rotation)
        {
            var owned = Instance.listener;
            owned.Target = null;
            owned.Self.rotation = rotation;
        }

        /// <summary>Follows <paramref name="listener"/>'s transform with Aura's own listener and disables <paramref name="listener"/>.</summary>
        [System.Obsolete("Aura owns the AudioListener. Call FollowListener with the object to hear from, and remove its AudioListener.")]
        public static void UseListener(AudioListener listener)
        {
            if (listener == null)
                throw new System.ArgumentNullException(nameof(listener));
            var aura = Instance;
            if (listener != aura.listener.Listener && listener.enabled)
            {
                listener.enabled = false;
                aura.disabledListeners.Add(listener);
            }
            FollowListener(listener.transform);
        }
    }
}
