# SOAP: Wiring Without Code

With the optional SOAP package installed, you connect parts of the game through assets in the Inspector: a health bar follows the player's health, a door opens when a lever raises an event, a counter shows how many enemies are alive. Each part references the asset in between, never the other part. The engineering side is described in [SOAP: ScriptableObject Architecture](../engineer/soap.md).

Nothing you wire this way keeps values between Play sessions: every session starts from what you authored.

## Variables and constants

Variables are the Runtime fields of a [Vault](vault.md#vaults): the player's Health, a level's Doors Opened. A field that the engineering team exposes as a **Vault reference** shows a **Constant** or **Vault field** choice: keep a constant, or pick a Vault and its field so the value follows that field.

## Events

1. Create an event channel: **Create ▸ Threadlink ▸ SOAP ▸ Event** for an event without a value, or a typed one such as **Int Event**.
2. Give the channel to whatever raises it, such as a lever or a trigger. A UnityEvent can also raise it: choose the channel and its **Raise** function.
3. To react, add **Add Component ▸ Threadlink ▸ SOAP ▸ Event Listener** (or **Int Event Listener** and the others), assign the channel and fill in its **Response**.

In Play mode the channel's Inspector shows its listeners and how often it was raised; a **Raise** button raises an Event by hand.

## Following a value

Add a binding beside what shows the value, from **Add Component ▸ Threadlink ▸ SOAP ▸ Bindings**, assign the Vault and field, and fill in **Changed**:

- **Text Binding** writes any field as text through a **Format**, such as `HP {0}` or `{0:0.0} m/s`, for a label or text component.
- **Int**, **Float**, **Bool**, **Vector3** and **Object Binding** pass the value itself, such as a **Float Binding** to a slider's value or a **Bool Binding** to a GameObject's active state. Choose the target's function under the dynamic entries of **Changed**, so it receives the value.

**Pass On Enable** sets the target when it appears, so it starts up to date.

## Tracking objects

Create **Create ▸ Threadlink ▸ SOAP ▸ GameObject Set** and add **Runtime Set Member** to the objects it tracks, such as every enemy prefab. A member is in the set while it is enabled. In Play mode the set's Inspector lists its members.
