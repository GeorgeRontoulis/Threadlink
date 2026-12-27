# Threadlink

The Threadlink core. Subsystems register at `SubsystemRegistration`, deploy before the first scene's Awake and shut down in reverse order; `ThreadlinkSubsystem<T>.TryGetSingleton` and `Instance` give access from anywhere. Asynchronous APIs return UniTask.

- **Iris** events (synchronous, awaited and requests) and **Chronos** game time (pause claims, time scale, playtime and an injectable simulation clock).
- **Content loading** by generated ID through Addressables, with the Content mapping.
- **Vault** data: designer-built Vaults whose Authored fields are read-only tuning data and whose Runtime fields are session game state, with change listeners, per-entity instances and saves; typed definitions prepared with `VaultAPI.Get`. With Timeline installed, Vault markers set Runtime fields from cutscenes; animation events can pass Vaults.
- **Generated IDs** and project ID domains, engineering settings, memory toolkits and project setup.
- The **Editor Workspace**: Hub, Validation, Configuration, Runtime monitor, Code Generation, Rendering, Content and Vault pages, and the Scenes toolbar.

Open **Threadlink ▸ Workspace** for the Hub, the Runtime monitor and project validation. Documentation: https://threadforge.gitbook.io/threadlink-documentation/
