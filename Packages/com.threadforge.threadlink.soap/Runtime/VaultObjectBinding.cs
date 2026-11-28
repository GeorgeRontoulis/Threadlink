namespace Threadforge.Threadlink
{
    using UnityEngine;
    using Object = UnityEngine.Object;

    /// <summary>Passes a field that holds an asset or object to its <b>Changed</b> event whenever it changes, while enabled. A reference field passes its asset as an <c>Object</c>.</summary>
    [AddComponentMenu("Threadlink/SOAP/Bindings/Object Binding")]
    public sealed class VaultObjectBinding : VaultBinding<Object> { }
}
