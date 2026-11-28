namespace Threadforge.Threadlink
{
    using UnityEngine;
    using Object = UnityEngine.Object;

    /// <summary>An event channel that carries an asset or object.</summary>
    [CreateAssetMenu(menuName = "Threadlink/SOAP/Object Event", order = 6)]
    public sealed class VaultObjectEvent : VaultEvent<Object> { }
}
