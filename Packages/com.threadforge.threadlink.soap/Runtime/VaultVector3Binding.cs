namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>Passes a field that holds a Vector3 to its <b>Changed</b> event whenever it changes, while enabled.</summary>
    [AddComponentMenu("Threadlink/SOAP/Bindings/Vector3 Binding")]
    public sealed class VaultVector3Binding : VaultBinding<Vector3> { }
}
