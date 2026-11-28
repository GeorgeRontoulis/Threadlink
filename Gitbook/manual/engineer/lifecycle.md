# Lifetimes

The Threadlink core owns every subsystem for the session (see [Architecture](architecture.md)). Inside game objects, bind what you subscribe to or load to the object that needs it: the subscription or the content is released when that object is destroyed, so a destroyed component never receives events or keeps content loaded.

```csharp
public sealed class CoinLabel : MonoBehaviour
{
    [SerializeField] private Text label;
    [SerializeField] private Image image;

    private async void Start()
    {
        Iris.Subscribe<CoinsChanged>(this, change => label.text = change.Total.ToString());
        var icon = await Content.LoadAsync<Sprite>(ContentAssets.Interface.Coin, this);
        image.sprite = icon.Asset;
    }
}
```

| API | Released when the owner is destroyed |
| --- | --- |
| `Iris.Subscribe<T>(owner, callback)`, `Iris.SubscribeAsync<T>(owner, listener)`, `Iris.Respond(owner, responder)` | The subscription or responder. |
| `Iris.OnUpdate(owner, …)`, `OnFixedUpdate`, `OnLateUpdate` | The frame callback. |
| `Content.LoadAsync(id, owner)`, `LoadAllAsync(label, owner)` | The loaded content. |
| `Content.InstantiateAsync(id, owner)` | The instance and the content it came from. |
| `vault.Subscribe<T>(field, owner, callback)`, `instance.Subscribe<T>(…)` | The listener of a Runtime field ([Vault](vault.md#listening-to-changes)). |
| `vault.CreateInstance(owner)` | The instance and its Runtime values ([Instances](vault.md#instances)). |
| `VaultAnimationEvents.Subscribe(owner, callback)` | The animation-event listener. |
| `channel.Subscribe(owner, callback)`, `reference.Subscribe(owner, callback)` | With SOAP: the listener of an event channel or a Vault reference ([SOAP](soap.md)). |

Without an owner, the call returns what you release yourself: dispose the `SubscriptionToken`, the responder, the `ResourceRequest` or the `VaultInstance`, usually with `using` or in `OnDestroy`. Whatever is still held when the session ends is released with it.
