namespace Threadforge.Threadlink
{
    using UnityEngine;
    using Object = UnityEngine.Object;

    /// <summary>Calls its <b>Response</b> with the value whenever a <see cref="VaultObjectEvent"/> is raised, while enabled.</summary>
    [AddComponentMenu("Threadlink/SOAP/Object Event Listener")]
    public sealed class VaultObjectEventListener : VaultEventListener<Object, VaultObjectEvent> { }
}
