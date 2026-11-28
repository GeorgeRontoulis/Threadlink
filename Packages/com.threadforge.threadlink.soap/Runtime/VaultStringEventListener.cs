namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>Calls its <b>Response</b> with the value whenever a <see cref="VaultStringEvent"/> is raised, while enabled.</summary>
    [AddComponentMenu("Threadlink/SOAP/String Event Listener")]
    public sealed class VaultStringEventListener : VaultEventListener<string, VaultStringEvent> { }
}
