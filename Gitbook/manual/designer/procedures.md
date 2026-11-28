# Designer Procedures

## Making an asset loadable

1. Make the asset addressable in the Addressables Groups window.
2. Open **Threadlink ▸ Content Mapping**, tick the entry and press **Apply**.
3. Tell engineering the ID, such as `ContentAssets.Characters.HeroPortrait`.

## Retiring content

1. Untick the entry in the Content mapping and press **Apply**. The ID becomes a tombstone, and code still using it produces a warning.
2. Remove the asset from Addressables only after engineering has updated the code.

## Adding tunable values without code

1. Add the value's ID to an ID domain that extends **Vault fields** (for example `Damage`).
2. Create a Vault (**Create ▸ Threadlink ▸ Vault**), add the field, choose **Authored** for tuning data or **Runtime** for state the game changes, then choose its kind and enter the value.
3. Tell engineering the Vault and the ID, such as `VaultFields.Damage`.

## Showing a value in the interface

With the SOAP package installed:

1. Make the value a Runtime field of a Vault, such as the player's `Health`.
2. On the label or text object, add **Add Component ▸ Threadlink ▸ SOAP ▸ Bindings ▸ Text Binding**, assign the Vault and the field, and set **Format**, such as `HP {0}`.
3. Under **Changed**, add the text component and choose its `text` property from the dynamic entries.

The label updates whenever the game changes the field. See [SOAP: Wiring Without Code](soap.md).

## Upgrading field sets from Threadlink 4.1

1. Keep **Project Settings ▸ Editor ▸ Asset Serialization Mode** on **Force Text**, and commit or back up the project.
2. Open **Threadlink ▸ Workspace ▸ Vault**. Field sets appear as Vaults marked ⚠.
3. Select **Migrate All**. A field set that names an unknown field stays marked and the Console names the field: add it to an ID domain that extends **Vault fields**, then migrate again.

See [Authoring migrations](vault.md#authoring-migrations).

## Tuning a definition

1. Select the definition asset or the variant you want to change, in the Project window or on the Workspace's **Vault** page.
2. In a variant, enable the override for each value you change; leave the others inherited.
3. Select **Validate Vault Asset** in the Inspector to check it.

## Adding a sound

1. Create an audio cue with **Create ▸ Threadlink ▸ Aura ▸ Audio Cue**.
2. Add clip variations, set the category and mixer group, and choose a voice limit and overflow policy.
3. Assign it where a component expects a cue: **Scene Music** for a scene's music, **Screen Sounds** for a screen, or a game component.

## Checking the project

Open **Threadlink ▸ Workspace** and select **Validation**. Errors identify assets the game would reject at runtime; warnings identify likely problems.

## Operating principles

- Identities are permanent: rename freely, but never reuse an identity for something else.
- Keep `.meta` files and identity ledgers with their assets.
- A failed validation is information, not an obstacle to hide: fix the asset rather than the check.
