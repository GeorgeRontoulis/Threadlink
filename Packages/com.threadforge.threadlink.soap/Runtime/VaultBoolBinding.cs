namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>Passes a field that holds true or false to its <b>Changed</b> event whenever it changes, while enabled.</summary>
    [AddComponentMenu("Threadlink/SOAP/Bindings/Bool Binding")]
    public sealed class VaultBoolBinding : VaultBinding<bool> { }
}
