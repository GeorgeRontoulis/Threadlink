# Vault: Data and Definitions

**Vault** holds the game's authored data. A **Vault** asset is a set of named, typed fields that designers build without code, one per entity: an enemy, a weapon, a level. Each field is either **Authored**, tuning data the game only reads, or **Runtime**, game state such as an enemy's current health that starts every session at its authored value and changes as the game plays. For data that needs a type of its own, engineers add **typed definitions**: most are prepared into values that never change while the game plays, and **live definitions** are read as they are, so tuning them in Play mode takes effect at once. Vault is part of the Threadlink core.

## The Vault page

**Threadlink ▸ Workspace ▸ Vault** lists every Vault and definition in the project, grouped by type. Type in the filter to narrow it by name, type or folder, and select one to edit it beside the list. ⚠ marks a definition that needs an authoring migration; **Migrate All** below the list migrates every marked one.

- **New** creates a Vault, or a definition of any type that has a creation menu entry, beside the selected one (or in `Threadlink User/Design/Definitions`).
- Right-click an entry to ping, duplicate or delete it. A duplicate gets its own identity, and so does a copy made in the Project window or on disk.
- To open an asset on the page, right-click it in the Project window and choose **Threadlink ▸ Open in Vault Page**, or use **Open in Vault Page** in its Inspector's context menu.

In Play mode, definitions can still be edited, and the change is kept after Play mode ends. A live definition applies the edit at once; any other typed definition keeps the value the running game already prepared until the next session. The page says which applies. Vaults are read-only in Play mode; their Inspector shows their [live Runtime values](#watching-runtime-values) instead.

## Vaults

A **Vault** holds the values of one entity, for data that does not need its own type: an enemy's damage, health and portrait, a weapon's range, a level's par time.

1. Create one with **Create ▸ Threadlink ▸ Vault**, or **New ▸ Threadlink ▸ Vault** on the Vault page.
2. Add a field and pick its ID from the dropdown.
3. Choose **Authored** or **Runtime** beside it.
4. Choose its kind with the button beside that: a number, text, true/false, a vector, color or rotation, a reference to an asset such as a sprite or prefab, or a kind the engineering team added. Then enter the value.

| Persistence | Use it for | While the game runs |
| --- | --- | --- |
| **Authored** | Tuning data: maximum health, damage, a portrait. | Read-only. |
| **Runtime** | Game state: current health, an unlocked flag, a counter. | Starts at the value you authored and changes as the game sets it. |

A Runtime field's changing value lives in the running game, never in the asset: the asset keeps what you authored, and every Play session and every launch of the game starts from it. Leaving Play mode therefore never leaves a changed Vault behind. Vaults are read-only while the game plays: edit them in Edit mode.

- **Field IDs** come from an [ID domain](identifiers.md#your-own-id-domains) that extends **Vault fields**: add an entry there to make a new field available. The Vault stores each field's permanent value, so renaming the entry keeps every Vault that uses it. Each field appears once in a Vault.
- **Families of Vaults:** set a **Parent**, and the Vault inherits every field of its parent; fields you add replace the inherited ones of the same ID. **Create Typed Variant** in the Inspector makes such a child. A child that inherits a Runtime field keeps its own runtime value.
- **One copy per entity:** the game can give each entity made from one Vault, such as every goblin in a level, its own Runtime values.
- **Saved games** keep only the Runtime values that changed, so a loaded game picks up values you retuned since it was saved.

### Watching Runtime values

In Play mode, a Vault's Inspector, and the Vault page with it, shows **Runtime values (this session)**: each Runtime field's current value, inherited ones included. Fields the game changed are highlighted, with their authored value beside them, and the panel counts the entities with their own values. It refreshes while the game runs. The Runtime monitor (**Threadlink ▸ Runtime Monitor**) lists every changed Vault with its changed values.

### Setting Runtime fields from a cutscene

A Timeline can set Runtime fields as it plays, such as opening a door or changing a character's mood at a point in a cutscene. This needs the Timeline package.

1. Add **Add Component ▸ Threadlink ▸ Vault Receiver** to a GameObject in the scene and assign the Vault it changes.
2. In the Timeline window, add a **Threadlink ▸ Vault Track** and bind it to that receiver.
3. Right-click the track and add a **Threadlink ▸ Vault Marker** where the change happens.
4. In the marker's Inspector, add a value for each field it sets: pick the field, choose its kind and enter the value.

Markers set Runtime fields only, and only while the game runs: previewing the timeline in Edit mode changes nothing. A value the Vault cannot take, such as one for an Authored field or of another kind, is reported in the Console and the marker's other values still apply. **Retroactive** in the marker's options also applies it when playback starts past it.

### Passing a Vault from an animation

An animation event can pass a Vault to the game, such as the damage and effects of one attack in an attack animation.

1. Add **Add Component ▸ Threadlink ▸ Vault Animation Events** beside the Animator.
2. In the animation, add an event, choose the function **ReceiveVault**, and set its **Object** to the Vault. Its string, float and int parameters come along with it.

The engineering team decides what the game does with the Vault it receives.

## Creating typed definitions

A typed definition is an asset type the engineering team wrote for data with its own rules, such as an enemy type whose health must be positive. The game prepares it into a value that never changes while it plays. Use the asset creation menu entry the engineering team added for the type (for example **Create ▸ Game ▸ Enemy Definition**), or **New** on the Vault page. A new asset receives a permanent identity and the type's current schema version. Moving or renaming the asset keeps its identity.

A **live definition** is read by the game as it is rather than prepared, for data a system reads while it runs, such as a level generator's recipe or a character's movement tuning: change a value in Play mode and the next use sees it. It is created, validated and migrated like any other definition, but has no variants.

Some fields hold one of several kinds of data, such as a reward that is coins, an item or an unlock. They show a type button: choose the kind, then fill in its values. Changing the kind keeps the values the two kinds share.

The Inspector shows the identity, schema and authored version. **Validate Vault Asset** checks the asset; a definition that fails validation also fails explicitly when the game prepares it, never silently.

## Variants and overrides

**Create Typed Variant** in the Inspector makes a child asset of the same type. A variant inherits every value from its parent and changes only the fields whose override is enabled:

- Enable an override to replace the inherited value.
- **Inherit** (shown per field) disables that override again; the parent's value applies.
- The Inspector shows where each value comes from along the parent chain.

Variants can have variants. A variant whose parent changes schema becomes invalid until it is migrated with the parent.

## Authoring migrations

When engineers change a definition type, they raise its schema version and write a conversion. Older assets then show a version mismatch. Select them and use **Apply Explicit Authoring Migration** in Edit mode, or **Migrate All** on the Vault page; each migration records Undo and restores the asset if conversion fails. Builds never upgrade definitions silently, so migrate every listed asset before building.

Vaults have a version too. Version 1 is the field set of Threadlink 4.1: a project that comes from 4.1 sees its field sets marked ⚠ and reading no fields until they are migrated. **Migrate All** converts them: each field keeps its value and becomes an Authored field, keyed by its permanent value from the project's Vault field ID domains. A field set that names a field no ID domain defines is left unchanged and the migration names the field; add it to an ID domain that extends Vault fields and migrate again. Migrate field sets before editing them, and keep text asset serialization (**Project Settings ▸ Editor ▸ Asset Serialization Mode ▸ Force Text**), which the migration reads.

Definition versions are separate from save-file migrations: changing a definition does not change saved games.
