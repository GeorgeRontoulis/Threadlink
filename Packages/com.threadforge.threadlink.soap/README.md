# Threadlink SOAP

An opt-in ScriptableObject architecture on Threadlink Vaults: Vault Runtime fields as variables, constant-or-field references, event channels with listener components, runtime sets and no-code field bindings. Every asset's runtime state lives in the session, so nothing carries over between Play sessions.

```csharp
[SerializeField] private VaultIntEvent damaged;                                  // Create > Threadlink > SOAP > Int Event
[SerializeField] private VaultReference<float> speed = new VaultReference<float>(5f); // a constant or a Vault field

private void Start() => damaged.Subscribe(this, amount => Debug.Log("Hit for " + amount));
public void Hit(int amount) => damaged.Raise(amount);
```

Designers wire the same assets without code through **Event Listener**, **Bindings** and **Runtime Set Member** components (**Add Component ▸ Threadlink ▸ SOAP**).

Documentation: https://threadforge.gitbook.io/threadlink-documentation/engineer-reference/soap
