# Vault Runtime API

Vault holds the game's authored data. A `Vault` asset is read as it is, straight from the asset: its Authored fields are read-only tuning data, and its Runtime fields are game state that code sets during the session. Typed definitions prepare into immutable values with `VaultAPI.Get`. Both are part of the core. Designers' side of it is described in [Vault: Data and Definitions](../designer/vault.md).

## Vaults

`Vault` (**Create ▸ Threadlink ▸ Vault**) is the container designers build without code: a Unity-serialized dictionary from `VaultField` keys to `VaultValue`s, each value stored with `[SerializeReference]` so it keeps only its own data, and each field marked **Authored** or **Runtime**. Use one per entity. Game code reads the asset as it is, sets its Runtime fields, listens to them and saves them:

```csharp
[SerializeField] private Vault goblin;

int damage = goblin.Get<int>(VaultFields.Damage);
if (goblin.TryGet(VaultFields.Portrait, out Sprite portrait))
    icon.sprite = portrait;

goblin.Set(VaultFields.Health, goblin.Get<int>(VaultFields.Health) - damage);
```

| API | Behavior |
| --- | --- |
| `Get<T>(field)` | The field's current value: its runtime value when a Runtime field has been set this session, otherwise its authored value, from this Vault or the nearest **Parent** that has the field. Throws when none has it or it holds another type. |
| `TryGet<T>(field, out T)` | The same, returning false instead of throwing. A reference reads as any of its base types, such as `Object` for a sprite. |
| `Set<T>(field, value)` | Sets a Runtime field for the rest of the session. Throws when no Vault has the field, it is Authored, it holds another type, or no Threadlink session is running. A reference field takes an asset of any type it holds, such as a sprite for an `ObjectReference`. |
| `TrySet<T>(field, value)` | The same, returning false instead of throwing. |
| `Reset(field)`, `ResetAll()` | Returns a Runtime field, or every Runtime field of this Vault, to its authored value. |
| `Subscribe<T>(field, callback)`, `Subscribe<T>(field, owner, callback)` | Calls the callback whenever the Runtime field changes ([Listening to changes](#listening-to-changes)). |
| `CreateInstance()`, `CreateInstance(owner)` | An entity's own Runtime fields over this Vault's authored data ([Instances](#instances)). |
| `Capture()`, `Restore(snapshot)` | The changed Runtime fields, for a save, and putting them back ([Saving Runtime fields](#saving-runtime-fields)). |
| `IsRuntime(field)` | Whether the field is a Runtime field. |
| `Contains(field)`, `Find(field)` | Whether the Vault or a parent has the field, and its authored `VaultValue`. |
| `Parent` | The Vault this one inherits from, or null. Set in the Inspector only. |
| `Fields`, `Count` | The fields authored on this Vault, without inherited ones. |

Reads and writes allocate nothing once a Runtime field has been set in the session; the first `Set` of a field creates its runtime value. A read with the wrong type only returns false, and reading a number or vector as `object` is the one read that boxes. Use Vaults from the main thread.

### Authored and Runtime fields

Authored fields are read-only at runtime by design:

- A Vault has no public API that changes its authored data, and its parent cannot be reassigned from code. `Set` on an Authored field throws.
- Values expose their data through read-only properties. A built-in kind holds a value type, a string or an object reference, so code that reads it cannot change the asset.
- The Inspector and the Vault page show Vaults read-only in Play mode.
- The **Vault** validator warns about a project's own kind that holds a mutable reference type, such as a list. Give such kinds a value type or a read-only collection, and use a Runtime field for state that changes.

Runtime fields are game state. Their runtime values live in `VaultAPI`, the session's Vault subsystem, never in the asset:

- A field's runtime value is created when it is first set, starting from its authored value, and is discarded when the session ends. Each Play session and each launch starts from what designers authored, and leaving Play mode leaves no changed asset behind.
- Runtime state belongs to the Vault it is set on: a child that inherits a Runtime field keeps its own value, and setting the parent's does not change the child's.
- Outside a session, such as in Edit mode tools, reads return authored values and `Set` throws.
- The **Runtime** monitor's Vault entry counts the Vaults and fields changed this session, the instances and the field listeners, and lists each changed Vault with its changed values. In Play mode a Vault's Inspector shows its live Runtime values.
- In the Editor, fields are named by their generated names in messages and tools (`VaultField.ToString()` returns `Health`); in players a field shows its value.

### Kinds and keys

Every kind can be Authored or Runtime.

| Kind (`VaultValue.…`) | Read as |
| --- | --- |
| `Integer`, `Long`, `Float`, `Double`, `Boolean`, `Text` | `int`, `long`, `float`, `double`, `bool`, `string` |
| `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Color` | The Unity type of the same name |
| `Rotation` | `Quaternion` (authored as Euler angles) |
| `ObjectReference` | The referenced asset, such as a `Sprite`, `AudioCue` or prefab |

A project adds a kind by deriving a `[Serializable]` class from `VaultValue<T>`, or from `VaultValue.Stored<T>` to keep the value as one serialized field. Expose the value only through `Value`, without setters. The kind then appears in the Vault's kind picker:

```csharp
[Serializable]
public sealed class DamageRange : VaultValue.Stored<Vector2>
{
    public DamageRange() : base(new Vector2(5, 10)) { }
}
```

The keys are generated: an [ID domain](editor-tooling.md#id-domains) that extends **Vault fields** generates `VaultFields.Name`, a `VaultField` holding the entry's stable integer value, so a misspelled field is a compile error. Assets and code store that value, never the name: renaming the entry renames the generated member and keeps every Vault that uses it. Zero is no field. Fields of type `VaultField` show a dropdown of the project's Vault fields.

Being a dictionary, a Vault holds each field once. The **Vault** validator reports a field without an ID or a value, and warns about a field no ID domain defines.

### Listening to changes

`Subscribe<T>(field, callback)` calls the callback with the new value whenever a Runtime field changes: set to a different value, reset or restored. Setting a field to the value it already has calls nothing. The subscription ends when its `SubscriptionToken` is disposed, when the owner passed to `Subscribe<T>(field, owner, callback)` is destroyed, or when the session ends, so no listener outlives its session:

```csharp
private void Start() => goblin.Subscribe<int>(VaultFields.Health, this, ShowHealth);   // ends when this component is destroyed

private void ShowHealth(int health) => label.text = health.ToString();
```

- `T` is the field's own type, such as `int` for an `Integer` and `Object` for an `ObjectReference`. Subscribing to an Authored field, which never changes, throws, and so does subscribing with another type or outside a session.
- Listeners run in subscription order. One that throws is logged and the others still run. A listener may set fields, including the one it listens to.
- A method group allocates its delegate once, when you subscribe; notifying allocates nothing.

To follow every change, subscribe to the `VaultChanged` Iris event: `Iris.Subscribe<VaultChanged>(owner, OnVaultChanged)`. It names the `Vault`, the `Instance` (null for the Vault's own fields) and the `Field`, and is published only while something listens to it.

### Instances

A Vault's own Runtime fields are shared by everything that reads it. For entities that each need their own state, such as every goblin in a level, create an instance:

```csharp
private VaultInstance stats;

private void Awake() => stats = goblin.CreateInstance(this);   // ends when this component is destroyed

public void Hit(int damage) => stats.Set(VaultFields.Health, stats.Get<int>(VaultFields.Health) - damage);
```

A `VaultInstance` has the Vault's read, write, reset, subscribe and save API. Its Authored fields read from the Vault; its Runtime fields start from their authored values, not from the Vault's runtime values, and change only in the instance. It ends when it is disposed, when the owner passed to `CreateInstance(owner)` is destroyed, or when the session ends. After that `IsAlive` is false, reads return authored values and writes are refused. Creating an instance allocates; using it does not.

### Saving Runtime fields

`Capture()` returns a `VaultSnapshot` of the Runtime fields changed this session, and `Restore(snapshot)` puts them back:

```csharp
[Save("game", 3)]
[MessagePackObject]
public sealed partial class GameSave
{
    [Key(0)] public int Coins { get; set; }
    [Key(1)] public VaultSnapshot Player { get; set; }
}

await Sentinel.Saves.SaveAsync(0, new GameSave { Coins = coins, Player = player.Capture() });

var loaded = await Sentinel.Saves.LoadAsync<GameSave>(0);
if (loaded.Succeeded)
    player.Restore(loaded.Value.Player);
```

- A snapshot keys each field by its stable integer value, so renaming a field keeps saves readable. Fields at their authored value are left out, so a restored game picks up authored values designers retuned since the save.
- `Restore` replaces the Runtime fields: fields in the snapshot take its values, the others return to their authored values, and listeners hear each change once. Entries for a field that no longer exists, has become Authored or now holds another type are skipped; the returned `VaultRestoreResult` counts the `Restored` and `Skipped` fields.
- Saved values are numbers, text, true/false, vectors, colors and rotations (`VaultSnapshot.Supports`). `Capture` throws for a changed field that holds an asset reference: save an ID or an index for it instead.
- Sentinel saves a `VaultSnapshot` member of a `[Save]` type as plain MessagePack values, with no Unity types ([Serialization](serialization.md#messagepack-codec)). Other storage can read a snapshot's entries and rebuild one with `Add`.

### Timeline

With the Timeline package installed, the `Threadforge.Threadlink.Timeline` assembly adds Vault markers ([designer steps](../designer/vault.md#setting-runtime-fields-from-a-cutscene)):

| Type | Role |
| --- | --- |
| `VaultMarker` | A marker holding values for Runtime fields. `ApplyTo(vault)` and `ApplyTo(instance)` set them and return how many applied; a value that cannot be set is logged and the rest still apply. |
| `VaultTrack` | A marker track bound to a `VaultReceiver`. |
| `VaultReceiver` | The component that applies markers: to its `Vault`'s own Runtime fields, or to `Instance` when code assigns a live `VaultInstance`. It applies nothing outside a session, so Edit mode previews change nothing. |

```csharp
receiver.Instance = boss.Stats;   // this cutscene changes the boss's own instance
```

Markers write typed values, so applying one allocates nothing for value kinds, and listeners hear the changes as from `Set`.

### Animation events

`VaultAnimationEvents` (**Add Component ▸ Threadlink ▸ Vault Animation Events**, beside an Animator) receives animation events whose function is `ReceiveVault` and whose Object is a Vault, and passes them to its listeners:

```csharp
private void Start() => GetComponent<VaultAnimationEvents>().Subscribe(this, OnAttack);

private void OnAttack(VaultAnimationEvent attack)
{
    int damage = attack.Vault.Get<int>(VaultFields.Damage);
    string bone = attack.Event.stringParameter;
}
```

`VaultAnimationEvent` carries the `Animator`, the `Vault` and the Unity `AnimationEvent` with its other parameters. Subscriptions end with their token, their owner or the component. An event without a Vault is reported as a warning.

## Typed definitions

A typed definition is an asset type with its own runtime type: use one for data whose values need validation, computing or a fixed shape that code is written against, such as an enemy type whose health must be positive. `VaultAsset<T>` definitions prepare once into an immutable `T` that game code reads, and `VaultVariant<T>` definitions inherit from a parent definition and override some of its values. `VaultDefinition`s are read as they are ([Live definitions](#live-definitions)).

### Defining a type

A definition has two halves: an immutable **runtime type** that game code reads, and an **authoring class** that designers edit. In the short form you write only the authoring class's fields; Threadlink generates the rest:

```csharp
public sealed partial class EnemyStats { }   // filled in by Threadlink

[CreateAssetMenu(menuName = "Game/Enemy Definition")]
public sealed partial class EnemyDefinition : VaultAsset<EnemyStats>
{
    [Tooltip("Name shown in the bestiary.")]
    public string DisplayName = "Slime";
    [Min(1)] public int Health = 30;
    public float Speed = 2;
    public List<ItemDefinition> Drops = new List<ItemDefinition>();
}
```

Because both classes are `partial`, Threadlink generates:

- on `EnemyStats`, one read-only property per serialized field (`DisplayName`, `Health`, `Speed`, and `Drops` as an `IReadOnlyList<ItemDefinition>`), documented with the field's tooltip, and a constructor;
- on `EnemyDefinition`, `BuildRuntime`, which copies the fields into a new `EnemyStats`. Arrays and lists are copied, so the runtime value never changes with the asset.

Serialized fields are the class's own public fields and `[SerializeField]` private ones, without `[NonSerialized]`. A runtime type with members of its own is not generated: write its constructor with parameters named after its properties, and Threadlink generates `BuildRuntime` to call it, matching each parameter to the field of the same name. Write `BuildRuntime` yourself to validate, compute or reshape values; Threadlink then generates nothing for that class.

| Diagnostic | Meaning |
| --- | --- |
| TL0002 | The mapping cannot be generated, for example because no field matches a constructor parameter. The message names it. |
| TL0003 | The definition (or a class containing it) is not `partial`, so nothing is generated. |
| TL0004 | Several definition classes use one empty `partial` runtime type; give it members by hand, or use one definition class. |

`Schema` identifies the definition type and defaults to a value derived from the runtime type, so definitions and variants of one runtime type share it. `SchemaVersion` defaults to 1. Override `Schema` with a fixed GUID only to keep it when the runtime type is renamed, and raise `SchemaVersion` when the authored fields change (see [Authoring versions](#authoring-versions)). The explicit form writes everything by hand:

```csharp
public sealed class EnemyStats
{
    public EnemyStats(string name, int health) => (Name, Health) = (name, health);

    public string Name { get; }
    public int Health { get; }
}

[CreateAssetMenu(menuName = "Game/Enemy Definition")]
public sealed class EnemyDefinition : VaultAsset<EnemyStats>
{
    public string DisplayName = "Slime";
    [Min(1)] public int Health = 30;

    protected override EnemyStats BuildRuntime(VaultContext context)
    {
        if (Health < 1)
            throw new InvalidOperationException("Health must be positive.");
        return new EnemyStats(DisplayName, Health);
    }
}
```

Game code reads the prepared value:

```csharp
EnemyStats stats = VaultAPI.Get(enemyDefinition);
```

| API | Behavior |
| --- | --- |
| `VaultAPI.Get(definition)` | The definition's runtime value. It is prepared once, on first use, and shared for the session. |
| `VaultAPI.Prepare(definition)` | The same value as a `VaultRecord<T>`, with its identity, schema and version. |
| `BuildRuntime(context)` | Builds the runtime value. Throw to reject invalid data; preparation fails with your message. |
| `ValidateAuthoring()` | Optional checks that run before every preparation and after a migration. Throw to reject the asset. |
| `MigrateAuthoring(sourceVersion)` | Converts an asset authored with an older `SchemaVersion`; see below. |

The runtime type must be truly immutable: expose read-only state and copy lists and arrays instead of handing out the asset's own. A prepared value does not change when the asset is edited later. Keep state that changes during play, such as an enemy's current health, in a Vault's Runtime fields or in your own objects.

Nested serializable data works as usual in authoring classes, and so does `[SerializeReference]` polymorphism: add `[SerializeReferenceButton]` so designers can choose each field's type in the Inspector ([Inspector helpers](editor-tooling.md#inspector-helpers)). Vault adds no reflection-based serializer. With Odin Inspector installed, definitions draw through Odin, so Odin attributes work in them ([Odin Inspector](editor-tooling.md#odin-inspector)).

### Preparation

Preparing a definition checks its schema and version, that its identity is set and unique, and that variants do not form a cycle. Any failure throws, naming the asset; nothing is silently skipped. A definition whose authored version differs from its type's `SchemaVersion` fails until it is migrated. A copy of an asset, made in the Project window or on disk, receives a new identity when it is imported; assets imported together that share one are reported by the Vault validator.

### Live definitions

A prepared value is shared for the session, so an edit made in Play mode reaches the game only in the next session. For data a system compiles or reads while it runs, such as a level generator's recipe or a controller's tuning, derive from `VaultDefinition` instead and read its fields directly:

```csharp
[CreateAssetMenu(menuName = "Game/Movement Tuning")]
public sealed class MovementTuning : VaultDefinition
{
    [Min(0)] public float WalkSpeed = 3;
    [Min(0)] public float SprintSpeed = 6;

    protected override void ValidateAuthoring()
    {
        if (SprintSpeed < WalkSpeed)
            throw new InvalidOperationException("Sprint speed must not be below walk speed.");
    }
}
```

| Member | Behavior |
| --- | --- |
| `Identity` | Permanent, assigned when the asset is created and kept when it moves; key derived data, such as a random seed, on it rather than on the asset's path. |
| `Schema` | Derived from the definition type's name; override with a fixed GUID only to keep it through a rename. |
| `SchemaVersion`, `MigrateAuthoring` | As for typed definitions ([Authoring versions](#authoring-versions)). |
| `ValidateDefinition()` | Checks the authored version is current, then runs `ValidateAuthoring()`. Call it where the data is first used, or from your own validation, to reject bad data with a message instead of clamping it. |

A live definition is listed and edited on the Vault page like any other, which notes in Play mode that edits apply at once. It has no runtime type and no variants; game code is responsible for not mutating it. Subclasses that override `Awake` or `OnValidate` must call the base method, which assigns the identity in the Editor.

### Variants

A variant inherits its values from a parent asset of the same runtime type and overrides some of them. In the short form, declare an empty `partial` class:

```csharp
[CreateAssetMenu(menuName = "Game/Enemy Variant")]
public sealed partial class EnemyVariant : VaultVariant<EnemyStats> { }
```

Threadlink generates a `VaultOverride<T>` field for each value of `EnemyStats`, `BuildDefault` (every override's value, used when the variant has no parent) and `ApplyOverrides` (the parent's value with every enabled override applied). A `VaultOverride<T>` field you declare yourself, named after a value, is used instead of a generated one; write either method yourself to replace the generated one.

By hand, store each overridable value in a `VaultOverride<T>` field and implement both methods:

| Method | Returns |
| --- | --- |
| `BuildDefault(context)` | The value used when the variant has no parent. |
| `ApplyOverrides(inherited, context)` | A new value: the parent's, with each enabled override applied through `field.Resolve(inherited.Value)`. |

```csharp
public sealed class EnemyVariant : VaultVariant<EnemyStats>
{
    public VaultOverride<int> Health;

    protected override EnemyStats BuildDefault(VaultContext context) => new EnemyStats("Enemy", 10);

    protected override EnemyStats ApplyOverrides(EnemyStats inherited, VaultContext context) =>
        new EnemyStats(inherited.Name, Health.Resolve(inherited.Health));
}
```

A variant must have its parent's schema and version. `VaultOverride<T>.Resolve` returns the inherited value while the override is disabled; `Reset` disables it again. The Inspector shows where each value comes from along the parent chain, and **Inherit** disables one override.

### Authoring versions

A new asset gets a permanent identity (a GUID) and its type's current `SchemaVersion`, recorded when it is created; moving or renaming it keeps both. An authoring class that overrides `Awake` or `OnValidate` calls the base method. When you change an authoring class's fields:

1. Raise `SchemaVersion`.
2. Override `MigrateAuthoring(sourceVersion)` to convert fields from each older version.
3. Have designers run **Apply Explicit Authoring Migration** on the listed assets in Edit mode, or **Migrate All** on the Workspace's Vault page, which lists them. Each migration records Undo and restores the asset if the conversion throws.

`Vault` itself is at version 2. Version 1 is the Threadlink 4.1 field set (`VaultFieldSetAsset`), whose assets load as Vaults that fail validation until migrated; the migration converts each field to an Authored field keyed by its stable value, resolved through the project's Vault field ID domains and their ledger ([Migrations](../designer/vault.md#authoring-migrations)).

Players never upgrade definitions on their own, so migrate every asset before building. Authoring versions are unrelated to save-file versions ([Serialization](serialization.md#versions-and-migrations)).

`VaultContext`, `VaultRecord<T>`, `IVaultSource<T>` and `VaultOverride<T>` are public for tools and tests.
