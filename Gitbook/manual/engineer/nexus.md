# Nexus: Scene Management

Nexus (`com.threadforge.threadlink.nexus`) moves between scenes. The next scene loads additively and stays hidden while it is prepared; only then is it presented and the previous scene unloaded. If loading or any preparation fails, the current scene stays on screen and nothing changes.

```csharp
await Nexus.LoadAsync(GameScenes.Forest);        // a scene in the active Build Profile
await Nexus.LoadAsync(ContentScenes.Levels.Forest); // a mapped Addressables scene

public sealed class Portal : MonoBehaviour
{
    [SerializeField] private SceneReference destination;   // a scene picker in the Inspector

    private void OnTriggerEnter(Collider other) => Nexus.LoadAsync(destination).Forget();
}
```

| API | Behavior |
| --- | --- |
| `Nexus.LoadAsync(SceneId)` | Loads a Build Profile scene, prepares it, presents it, unloads the previous one. Returns the `SceneTransition`. A `SceneReference` converts to its `SceneId`. |
| `Nexus.LoadAsync(ContentSceneId)` | The same for a mapped Addressables scene (see [Resource Loading](resource-loading.md#content-mapping)). |
| `Nexus.HoldAsync(...)` | Keeps a scene loaded but hidden, for instant transitions later. Release the returned `SceneHold`. |
| `Nexus.CurrentScene` | The presented scene (or the active scene before the first transition). |
| `Nexus.IsTransitioning` | Whether a transition is running. |
| `Nexus.AddTransitionStep(prepare, committed)` | Joins every transition: `prepare` runs after the next scene loads and before it is shown (failing it keeps the current scene); `committed` runs after presentation. Dispose to leave. |
| `Nexus.UseCurtain(ISceneCurtain)` | Covers every transition: the curtain closes before the next scene loads and opens after presentation or failure. One at a time; dispose to remove it. `FadeCurtain` is a ready-made colour fade. |

When the session ends, Nexus closes admission and cancels queued transitions. After the active transition leaves the navigation gate, Nexus hides the current scene and starts releasing all remaining scenes together, including hidden holds. `SceneNavigator.ShutdownAsync()` waits for all cleanup, including unloads already in progress, and reports failures together.

## Scene IDs

Threadlink generates `GameScenes` from the scenes in the active Build Profile (see [Generated IDs](editor-tooling.md#generated-ids)); it regenerates when the scene list changes. A `SceneId` is the scene asset's GUID plus its path, so moving or renaming a scene keeps references working. The generated class registers the scenes' current paths with `Nexus.AddScenes` before the first scene loads. Designer data uses a `SceneReference` field, which stores the same ID and shows a scene picker; `IsAssigned` tells whether one was chosen. A scene that is not in the active Build Profile fails the transition and the current scene stays.

Nexus announces each transition on Iris: `SceneTransitionStarted` before the next scene loads (show a loading screen, lock input), then `SceneChanged` after presentation, or `SceneTransitionFailed` when the transition fails or is cancelled and the current scene stays. `SceneTransitionFailed.Error` is an `OperationCanceledException` for a cancelled transition. See [Framework Events](events.md).

## Presentation

A loaded scene's roots are deactivated until presentation and reactivated with their authored active state; the presented scene becomes the active scene, for Build Profile and Addressables scenes alike. Author scene roots inactive if nothing may run before presentation. Transitions are serialized: one runs at a time.

Hiding and showing a scene change only the roots that are still in it. An object moved into another scene with `SceneManager.MoveGameObjectToScene`, such as a player carried from a held scene into the next level, belongs to that scene: hiding the scene it came from leaves it as it is.

## Curtains

A curtain covers the screen while the scene changes: a fade, or a loading screen. Nexus closes it after `SceneTransitionStarted` and before the next scene loads, waiting for it to finish; it opens it after presentation, or after a failure has left the current scene on screen, without waiting.

```csharp
public sealed class SceneFades : ThreadlinkSubsystem<SceneFades>
{
    private FadeCurtain fade;
    private IDisposable curtain;

    protected override void OnSubsystemInit()
    {
        fade = new FadeCurtain(0.35f);           // black, 0.35 s each way, in unscaled time
        curtain = Nexus.UseCurtain(fade);
    }

    protected override void OnSubsystemDeinit()
    {
        curtain.Dispose();
        fade.Dispose();
    }
}
```

`FadeCurtain(closeSeconds, openSeconds, color)` draws above everything with no Canvas, camera or render pipeline dependency, and reports its `Coverage` from 0 to 1. For a loading screen, implement `ISceneCurtain`: `CloseAsync(SceneTransitionStarted, token)` shows it, `OpenAsync(token)` hides it.

## Joining transitions

Use a transition step for anything that must be ready when the scene appears:

```csharp
public sealed class LoadingCurtain : ThreadlinkSubsystem<LoadingCurtain>
{
    private IDisposable step;

    // Joining Nexus connects to another subsystem: the initialization phase.
    protected override void OnSubsystemInit() =>
        step = Nexus.AddTransitionStep(async (transition, token) => await WarmUpAsync(transition.To, token));

    protected override void OnSubsystemDeinit() => step.Dispose();
}
```

Aura's scene music is such a step: see [Aura](aura.md).
