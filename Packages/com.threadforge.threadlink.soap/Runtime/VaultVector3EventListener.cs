namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>Calls its <b>Response</b> with the value whenever a <see cref="VaultVector3Event"/> is raised, while enabled.</summary>
    [AddComponentMenu("Threadlink/SOAP/Vector3 Event Listener")]
    public sealed class VaultVector3EventListener : VaultEventListener<Vector3, VaultVector3Event> { }
}
