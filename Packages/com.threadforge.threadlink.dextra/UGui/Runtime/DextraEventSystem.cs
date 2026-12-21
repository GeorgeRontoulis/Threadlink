namespace Threadforge.Threadlink
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.Events;
    using UnityEngine.EventSystems;
    using UnityEngine.InputSystem;
    using UnityEngine.InputSystem.UI;
    using UnityEngine.SceneManagement;

    /// <summary>
    /// The session's one EventSystem for uGUI, created by Dextra with an Input System UI module, so no scene needs to
    /// place one. EventSystems placed in scenes are disabled while it runs (and enabled again at shutdown). Configure it in
    /// Project Settings ▸ Threadlink ▸ Dextra: Provide Event System, and the UI Actions it reads.
    /// </summary>
    public sealed class DextraEventSystem : ThreadlinkSubsystem<DextraEventSystem>
    {
        private GameObject host;
        private EventSystem events;
        private InputSystemUIInputModule module;
        private InputActionAsset actions;
        private readonly List<InputActionReference> references = new List<InputActionReference>();
        private readonly List<Behaviour> disabled = new List<Behaviour>();
        private UnityAction<Scene, LoadSceneMode> sceneLoaded;

        /// <inheritdoc />
        public override string Name => "Dextra Event System";

        /// <summary>The session's EventSystem, or null when Provide Event System is off.</summary>
        public static EventSystem Current => TryGetSingleton(out var system) ? system.events : null;

        /// <summary>Its Input System UI module, or null when Provide Event System is off.</summary>
        public static InputSystemUIInputModule Module => TryGetSingleton(out var system) ? system.module : null;

        /// <inheritdoc />
        protected override void OnSubsystemBoot()
        {
            var settings = DextraSettings.Current;
            if (!settings.ProvideEventSystem)
                return;
            host = new GameObject("Threadlink Event System") { hideFlags = HideFlags.DontSave };
            host.SetActive(false);
            if (Application.isPlaying)
                Object.DontDestroyOnLoad(host);
            events = host.AddComponent<EventSystem>();
            module = host.AddComponent<InputSystemUIInputModule>();
            if (settings.UIActions != null)
            {
                // A copy, so enabling the UI actions never touches the project's asset or a player's actions.
                actions = Object.Instantiate(settings.UIActions);
                // Setting actionsAsset only remaps existing references. A new inactive module has none.
                var mapName = settings.MapName(actions, settings.InterfaceMap);
                var map = actions.FindActionMap(mapName ?? "UI");
                if (map == null && actions.actionMaps.Count == 1)
                    map = actions.actionMaps[0];
                if (map != null)
                {
                    module.actionsAsset = actions;
                    module.point = Bind(map, "Point");
                    module.move = Bind(map, "Navigate");
                    module.submit = Bind(map, "Submit");
                    module.cancel = Bind(map, "Cancel");
                    module.leftClick = Bind(map, "Click");
                    module.rightClick = Bind(map, "RightClick");
                    module.middleClick = Bind(map, "MiddleClick");
                    module.scrollWheel = Bind(map, "ScrollWheel");
                    module.trackedDevicePosition = Bind(map, "TrackedDevicePosition");
                    module.trackedDeviceOrientation = Bind(map, "TrackedDeviceOrientation");
                }
                if (references.Count == 0)
                {
                    Debug.LogWarning("Dextra found no UI actions in the selected asset. Using Input System defaults.", settings.UIActions);
                    module.AssignDefaultActions();
                }
            }
            else
                module.AssignDefaultActions();
            host.SetActive(true);
            // uGUI makes the first EventSystem enabled current; Dextra's is the game's, whatever came before it.
            EventSystem.current = events;
            sceneLoaded = OnSceneLoaded;
            SceneManager.sceneLoaded += sceneLoaded;
        }

        private InputActionReference Bind(InputActionMap map, string name)
        {
            var action = map.FindAction(name);
            if (action == null)
                return null;
            var reference = InputActionReference.Create(action);
            references.Add(reference);
            return reference;
        }

        // Scenes loaded before boot get their EventSystems checked too.
        /// <inheritdoc />
        protected override void OnSubsystemInit() => DisableOthers();

        /// <inheritdoc />
        protected override void OnSubsystemShutdown()
        {
            if (sceneLoaded != null)
                SceneManager.sceneLoaded -= sceneLoaded;
            sceneLoaded = null;
            if (host != null)
                host.SetActive(false);
            foreach (var behaviour in disabled)
                if (behaviour != null)
                    behaviour.enabled = true;
            disabled.Clear();
            Destroy(host);
            foreach (var reference in references)
                Destroy(reference);
            references.Clear();
            Destroy(actions);
            host = null;
            actions = null;
            events = null;
            module = null;
        }

        /// <inheritdoc />
        public override void Report(MonitorReport report)
        {
            report.Summary(events != null ? "providing" : "off");
            if (!report.Detailed || events == null)
                return;
            report.Section("Event system");
            report.Field("Current", EventSystem.current == events ? "Dextra's" : EventSystem.current != null ? EventSystem.current.name : "—", EventSystem.current == events ? MonitorTone.Good : MonitorTone.Bad);
            report.Field("Selected", events.currentSelectedGameObject != null ? events.currentSelectedGameObject.name : "—");
            report.Field("UI actions", actions != null ? actions.name : "Input System defaults", MonitorTone.Muted);
            report.Field("Scene event systems disabled", disabled.Count, MonitorTone.Muted);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => DisableOthers();

        // One EventSystem decides what is selected and receives input; a second one fights it. Edit Mode scenes are left alone.
        private void DisableOthers()
        {
            if (!Application.isPlaying || events == null)
                return;
            foreach (var other in Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include))
            {
                if (other == events || !other.enabled)
                    continue;
                foreach (var input in other.GetComponents<BaseInputModule>())
                    if (input.enabled)
                    {
                        input.enabled = false;
                        disabled.Add(input);
                    }
                other.enabled = false;
                disabled.Add(other);
                Debug.LogWarning(
                    "Dextra provides the game's EventSystem, so it disabled the one on '" + other.name
                        + "'. Remove it, or turn off Provide Event System in Project Settings ▸ Threadlink ▸ Dextra.",
                    other
                );
            }
        }

        private static void Destroy(Object target)
        {
            if (target == null)
                return;
            if (Application.isPlaying)
                Object.Destroy(target);
            else
                Object.DestroyImmediate(target);
        }
    }
}
