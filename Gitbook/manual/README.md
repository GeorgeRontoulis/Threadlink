# Threadlink Framework

![Powered by Threadlink. Weaving worlds together.](.gitbook/assets/threadlink-banner.png)

**Threadlink** is a Unity framework for the systems every game rebuilds: events, game time and pausing, content loading, scene transitions, input and screens, audio, designer-built data and typed definitions, transactional saves, platform services, deterministic simulation and diagnostics. Each feature is a **subsystem** that Threadlink deploys before the first scene and reaches from anywhere: `Iris.Publish`, `Chronos.Pause`, `Nexus.LoadAsync`, `Aura.Play`, `Dextra.Player`, `Sentinel.Saves`, `VaultAPI.Get`, `Content.LoadAsync`. Your own systems are subsystems too. An optional package adds a ScriptableObject workflow, [SOAP](engineer/soap.md), for teams that wire game logic through assets in the Inspector.

This is the reference for the Threadlink packages, their Editor tooling and their authoring workflows.

## How this manual is organized

| Part | Audience | Contents |
|---|---|---|
| [Getting Started](getting-started/requirements.md) | All | Requirements, installation from OpenUPM, the Showcase and the starter project. |
| [Foundations](foundations/purpose.md) | All | Purpose, package families and dependency rules. |
| [Designer Reference](designer/README.md) | Content authors | Identifiers and tombstones, Vaults and typed definitions, SOAP wiring, audio cues, input prompts, localized text and content registration. Requires no C#. |
| [Engineer Reference](engineer/README.md) | Programmers | Architecture and the API of every package, Vaults and the optional SOAP package, saving and platform providers, deterministic and memory tooling, diagnostics, Editor tooling and performance. |
| [Reference](reference/service-access.md) | All | Subsystem access, menus and asset-creation entries, terminology. |

> API names, menu paths and asset-creation entries in this manual come from the package source. Where a capability needs hardware, an account or an SDK to verify, the page says so.

## Where to start

- **New to Threadlink:** [Installation and Project Setup](getting-started/installation.md), then open the [Showcase](getting-started/showcase.md) from **Threadlink ▸ Workspace ▸ Hub**, then the [Starter Project](getting-started/starter.md).
- **Designers:** [Registering Content](designer/registering-content.md), [Vault: Data and Definitions](designer/vault.md) and, with the SOAP package, [SOAP: Wiring Without Code](designer/soap.md).
- **Engineers:** [Architecture](engineer/architecture.md), [Subsystem Access](reference/service-access.md) and [Iris](engineer/iris.md).

---

*Threadlink Framework — Reference Manual. Developed and maintained by Threadforge.*

*Lead Developer: George Rontoulis*
