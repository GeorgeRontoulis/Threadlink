namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>Calls its <b>Response</b> with the value whenever a <see cref="VaultBoolEvent"/> is raised, while enabled.</summary>
    [AddComponentMenu("Threadlink/SOAP/Bool Event Listener")]
    public sealed class VaultBoolEventListener : VaultEventListener<bool, VaultBoolEvent> { }
}
