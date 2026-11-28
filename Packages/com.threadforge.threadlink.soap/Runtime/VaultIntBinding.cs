namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>Passes a field that holds a whole number to its <b>Changed</b> event whenever it changes, while enabled.</summary>
    [AddComponentMenu("Threadlink/SOAP/Bindings/Int Binding")]
    public sealed class VaultIntBinding : VaultBinding<int> { }
}
