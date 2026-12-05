# Toolkit: Helpers

Small building blocks most games write for themselves. They are part of the core (`Threadforge.Threadlink`), except where noted.

## Components

| Type | Use |
| --- | --- |
| `SceneBehaviour` | A `MonoBehaviour` base with `CachedTransform`, cached when the component is validated, and `Discard()`, which its owner calls to destroy the object. Scene objects use Unity's own messages (`Awake`, `Start`, `OnDestroy`) for their lifecycle. Override `OnValidate` and call the base. |
| `AnimationEventsReceiver` | Turns Animation Events into C# events, so code subscribes instead of naming its own methods in clips. Add it beside the `Animator`, point each Animation Event at `ReceiveVoid`, `ReceiveFloat`, `ReceiveInteger`, `ReceiveString`, `ReceiveUnityObject` or `ReceiveEvent`, and subscribe to `OnVoidReceived`, `OnFloatReceived` and the others. |

```csharp
receiver.OnStringReceived += (animator, name) => { if (name == "Footstep") Aura.Play(step, transform); };
```

## Types

| Type | Use |
| --- | --- |
| `ushort2` | Two 16-bit unsigned integers, such as a grid cell, converting to and from `int2` and `uint2`. |

## Serialized dictionaries

Unity serializes `Dictionary<TKey, TValue>` fields itself, so Threadlink has no dictionary type of its own. Mark the field `[SerializeField]`, even when it is public; `[DictionaryDisplay]` sets how the Inspector lays it out. Keys can be enums, numbers, strings, structs or asset references; values can also be arrays and lists.

`[SerializeReference]` is not allowed on a dictionary. For polymorphic values, make the value a small `[Serializable]` class with a `[SerializeReference]` field or array, named for what it holds:

```csharp
[Serializable]
public sealed class Rewards
{
    [SerializeReference, SerializeReferenceButton] public IReward[] Items = new IReward[0];
}

[SerializeField] private Dictionary<Difficulty, Rewards> rewards = new();
```

## Extensions

| Member | Use |
| --- | --- |
| `value.SetFlag(flag)`, `ClearFlag(flag)`, `HasFlagUnsafe(flag)` | Enum flags without boxing, for any enum size. `HasFlagUnsafe` is true when any bit is shared. |
| `a.IsSimilarTo(b)` | Floats (and `Vector2`, `Vector3`) equal within a relative tolerance of 1e-6. NaN equals nothing. |
| `task.Share()` | A `UniTask` or `UniTask<T>` that any number of consumers can await, before or after it completes; results, failures and cancellation reach every one. Use it instead of UniTask's `.Preserve()`, which supports a second awaiter only after completion. |
| `list.DisposeSafely()` | Disposes an `UnsafeList<T>` only if it was created. |
| `this.CacheSibling(ref field)` | Assigns the sibling component of the field's type when the object has one, typically from `OnValidate`, so the reference is serialized instead of looked up at runtime. |
| `reference.GetSafeLocalizedString(fallback)` | Dextra: the string of a `LocalizedString` in the current locale, or the fallback when it names no table entry. |

## Animator names

`AnimatorHashes` is generated from the project's Animator Controllers: see [Generated IDs](editor-tooling.md#generated-ids).

```csharp
[SerializeField] private AnimatorHashes speed = AnimatorHashes.Speed;   // a dropdown in the Inspector

animator.SetFloat((int)speed, velocity.magnitude);
animator.Play((int)AnimatorHashes.Idle);
```

A parameter or state that is renamed or removed stays in the enumeration as an obsolete member, so code that uses it warns instead of breaking. Names that collide once made into identifiers (`Speed` and `speed`) keep the first one plain and append the hash to the others.
