# Resource Loading

Content loads by generated, typed IDs through the core (`com.threadforge.threadlink`), with Addressables as the default backend.

## Content mapping

Addressables is the source of truth for content: groups, addresses, labels, delivery and builds. The **Content mapping** (**Threadlink ▸ Content Mapping**, the Workspace's Content page) ticks the Addressables entries game code loads by ID. Applying writes three read-only dictionaries in **Project Settings ▸ Threadlink ▸ Content** (`ContentSettings`), one per load strategy, and generates their IDs:

| Load strategy | Dictionary | Generated class |
| --- | --- | --- |
| Any asset (`UnityEngine.Object`) | `ContentAssetId` → `AssetReference` | `ContentAssets.Group.Name` |
| Prefab (`GameObject` or a root component) | `ContentPrefabId` → `AssetReferenceGameObject` | `ContentPrefabs.Group.Name` |
| Scene (`SceneInstance`) | `ContentSceneId` → `AssetReference` | `ContentScenes.Group.Name` |

- An ID's value derives from the entry's asset GUID when it is first mapped and never changes, so renaming, moving or regrouping the asset keeps serialized fields and saves valid. The generated member follows the asset's current group and name; an unmapped entry stays as an obsolete tombstone.
- Fields of type `ContentAssetId`, `ContentPrefabId` or `ContentSceneId` show a dropdown of the mapped entries, so designer data refers to content without strings.
- In the Editor and in development builds, an ID's `ToString()` and `TryGetName(out name)` give its asset's name, which the generated classes register with `ContentNames`. Release builds carry no names: an ID prints its kind and value, such as `Prefab 1842973211`.
- Tools map entries through `ContentMapping.Map(paths)`, `Unmap`, `IsMapped` and `Apply`, exactly as ticking them on the page does.
- Assets load through their Addressables reference. The **Content** validator reports mapped entries that are no longer addressable, whose kind changed, or whose group excludes GUIDs from the catalog (**Include GUIDs in Catalog**).

## Loading

```csharp
var portrait = await Content.LoadAsync<Sprite>(ContentAssets.Characters.HeroPortrait, owner: this);  // released with this
icon.sprite = portrait.Asset;

var slime = await Content.InstantiateAsync<Enemy>(ContentPrefabs.Characters.Slime, spawn.position, spawn.rotation);
Enemy enemy = slime.Asset;                 // the instance's root component, as your Enemy type
slime.Dispose();                           // releases it: destroys the instance

var cave = await Content.LoadSceneAsync(ContentScenes.Levels.Cave);              // or Nexus.LoadAsync for a transition
var forest = await Content.LoadAllAsync<AudioCue>(ContentLabels.Forest, owner: this); // every asset with the label
```

| API | Behavior |
| --- | --- |
| `Content.LoadAsync<T>(ContentAssetId[, token])` / `(id, owner)` | Loads an asset as `T`, any `UnityEngine.Object` type it can load as. One request per call; the asset stays loaded until the request is released, or until the `MonoBehaviour` owner is destroyed. |
| `Content.LoadAllAsync<T>(ids)` | Loads several assets; if any fails, the others are released. |
| `Content.LoadAsync(ContentPrefabId)` / `LoadAsync<T>(ContentPrefabId)` | Loads a prefab without instantiating it, as a `GameObject` or its root component `T`. |
| `Content.InstantiateAsync(ContentPrefabId[, position, rotation, parent])`, `InstantiateAsync<T>(…)` / `(id, owner)` | Instantiates a prefab, as a `GameObject` or its root component `T`; releasing the request destroys the instance. |
| `Content.LoadSceneAsync(ContentSceneId)` | An additive scene you manage yourself. Use [Nexus](nexus.md) for transitions. |
| `Content.LoadAllAsync<T>(label[, token])` / `(label, owner)` | Every asset with an Addressables label as one request (`ResourceRequest<IList<T>>`); releasing it releases them all. A component type loads labeled prefabs and holds each root's component. |
| `ResourceRequest<T>` | `Asset`, `IsReleased`, `Dispose()` (releases; idempotent, so `using` works), `ReleaseAsync()` (releases and awaits backend cleanup). |
| `Content.AssetsOf<T>()` | The mapped assets whose main type is `T` or derives from it, such as every `AudioCue`, without loading any. Types are recorded when the mapping is applied; the **Content** validator lists mapped assets without a recorded type, which the next Apply records. Assets mapped from code are not included. |
| `Content.Map(id, key)` | Maps an ID to a backend key from code, for tests, tools and content generated at runtime. |
| `Content.UseBackend(backend)` | Loads through another `IContentBackend` (Resources, streamed or generated content); `null` returns to Addressables. |

Each call is its own request, with no hidden cache: loading the same asset twice gives two requests, each released separately, and Addressables counts the references. An unmapped ID throws `KeyNotFoundException`; loading an asset as a component, or a prefab as an asset type, throws before anything loads; a prefab without the requested root component is released and throws `InvalidOperationException`. A custom `IContentBackend` implements `Acquire` and, for labels, `AcquireLabel`. The Runtime monitor shows outstanding requests under Content. Requests marked `Releasing` have already been returned by their owners and are waiting on backend cleanup. Only requests still held when the session ends produce a warning. A load that fails (not one that is cancelled) is also announced as `ContentLoadFailed` on Iris, with the content's identity, the kind of request and the error, for diagnostics.

