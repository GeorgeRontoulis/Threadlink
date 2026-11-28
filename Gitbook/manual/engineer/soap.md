# SOAP: ScriptableObject Architecture

`com.threadforge.threadlink.soap` is an optional package for projects that connect game logic through assets in the Inspector, the ScriptableObject architecture pattern (SOAP). It is built on Vaults: a Vault's Runtime fields are the variables, and the package adds references, event channels, runtime sets and components that wire them without code. Designers' side of it is described in [SOAP: Wiring Without Code](../designer/soap.md).

## When to use it

SOAP suits connections between parts that should not reference each other: a health bar that follows the player's health, a door that opens when a lever's event is raised, a spawner that counts the enemies alive. Each part references the asset in between, so scenes and prefabs stay independent and designers rewire them in the Inspector.

Systems with logic and lifetimes of their own, such as saving, loading or audio, are subsystems ([Architecture](architecture.md)). The two mix freely: a subsystem can raise a channel or set a Vault field, and a listener component can call a subsystem.

Two classic SOAP problems do not arise:

- **State that outlives a Play session.** Assets keep no runtime state. Vault Runtime fields, channel listeners and runtime set members live in the session and are discarded when it ends, so every Play session and every launch starts from what was authored, with or without a domain reload.
- **One asset per variable.** The variables are fields of a Vault, one Vault per entity, so a character's health, mana and gold are three fields of one asset.

## Install

```bash
openupm add com.threadforge.threadlink.soap
```

The package is opt-in: installing the whole framework from the Hub leaves it out, and the Hub lists it to install on its own. It depends on the core only.

## Variables

A variable is a Runtime field of a Vault: it starts every session at its authored value, changes with `Set`, notifies its listeners and can be saved ([Vaults](vault.md#vaults)). Authored fields are constants that never change at runtime. An entity that needs its own copy, such as each enemy, uses a [Vault instance](vault.md#instances).

## References

`VaultReference<T>` is a serialized field that designers set to either a constant or a field of a Vault:

```csharp
[SerializeField] private VaultReference<float> speed = new VaultReference<float>(5f);

private void Update() => transform.position += transform.forward * (speed.Value * Time.deltaTime);
```

| API | Behavior |
| --- | --- |
| `Value`, implicit conversion to `T` | The constant, or the Vault field's current value. Throws when the Vault is missing or has no such value. |
| `TryGet(out T)` | The same, returning false instead of throwing. |
| `TrySet(value)` | Sets the referenced Runtime field. False for a constant, an Authored field, or a value the Vault cannot take. |
| `Subscribe(callback)`, `Subscribe(owner, callback)` | Calls the callback whenever the referenced Runtime field changes. A constant or an Authored field never changes, so the token does nothing. |
| `IsConstant`, `Vault`, `Field` | What the reference reads. |

A reference to an asset field can use a derived type, such as `VaultReference<Sprite>` for a field holding a sprite.

## Event channels

An event channel is an asset that code and components raise and listen to without referencing each other.

| Asset (**Create ▸ Threadlink ▸ SOAP ▸**) | Carries |
| --- | --- |
| `VaultEvent` (**Event**) | Nothing |
| `VaultIntEvent`, `VaultFloatEvent`, `VaultBoolEvent`, `VaultStringEvent`, `VaultVector3Event`, `VaultObjectEvent` | An `int`, `float`, `bool`, `string`, `Vector3` or asset |

```csharp
[SerializeField] private VaultIntEvent damaged;

private void Start() => damaged.Subscribe(this, OnDamaged);   // ends when this component is destroyed

public void Hit(int amount) => damaged.Raise(amount);
```

- `Raise` calls every listener in subscription order and allocates nothing. A listener that throws is logged and the others still run. Outside a session there are no listeners, so raising does nothing.
- `Subscribe(callback)` and `Subscribe(owner, callback)` return a `SubscriptionToken`; a subscription ends with its token, its owner or the session. Listening outside a session throws.
- `ListenerCount` and `RaisedCount` describe the current session. In Play mode the channel's Inspector shows them, with a **Raise** button for a `VaultEvent`.
- `VaultEventRaised` is published through Iris for every raise while something subscribes to it, for tools and logs.

For a project's own type, derive a sealed channel and, for a listener component, a sealed listener:

```csharp
[CreateAssetMenu(menuName = "Game/Damage Event")]
public sealed class DamageEvent : VaultEvent<Damage> { }

public sealed class DamageListener : VaultEventListener<Damage, DamageEvent> { }
```

Listener components (**Add Component ▸ Threadlink ▸ SOAP ▸ Event Listener**, or the typed **Int Event Listener** and others) call their **Response** UnityEvent while enabled. Their `Channel` and `Response` are also available to code.

## Runtime sets

A runtime set is an asset that tracks live objects of one kind, such as every enemy in the level, so systems read them without finding them.

```csharp
public sealed class Enemy : MonoBehaviour
{
    [SerializeField] private EnemySet set;
    private void OnEnable() => set.Add(this);
    private void OnDisable() => set.Remove(this);
}

[CreateAssetMenu(menuName = "Game/Enemy Set")]
public sealed class EnemySet : VaultRuntimeSet<Enemy> { }
```

| API | Behavior |
| --- | --- |
| `Add(member)`, `Remove(member)` | Adds or removes a member; false when it is already in the set, or not in it. `Add` returns false outside a session. |
| `Count`, `this[index]`, `Contains(member)` | The members in the order they were added. Reading allocates nothing; to remove members while going through the set, go from the last index down. |
| `Clear()` | Removes every member. |

`GameObjectRuntimeSet` (**Create ▸ Threadlink ▸ SOAP ▸ GameObject Set**) with the **Runtime Set Member** component tracks GameObjects with no code. Members live in the session, so every session starts empty; in Play mode the set's Inspector lists them.

## Bindings

Binding components follow one field of a Vault while enabled and pass its value to a UnityEvent whenever it changes, such as a health bar's fill or a label's text:

| Component (**Add Component ▸ Threadlink ▸ SOAP ▸ Bindings ▸**) | Passes |
| --- | --- |
| **Int**, **Float**, **Bool**, **Vector3**, **Object Binding** | The field's value, of the field's own type (`Object` for an asset) |
| **Text Binding** | Any field as text, through a **Format** such as `HP {0}` or `{0:0.0} m/s`; assets pass their name |

**Pass On Enable** passes the current value when the component is enabled, so the target starts up to date. An Authored field is passed once, since it never changes. Code can assign `Instance` to follow one entity's `VaultInstance` instead of the Vault. For a project's own kind, derive a sealed `VaultBinding<T>`.

## Diagnostics

The Runtime monitor's **SOAP** entry lists the channels and runtime sets used this session, with each channel's listeners and raises and each set's members ([Diagnostics](diagnostics.md)).
