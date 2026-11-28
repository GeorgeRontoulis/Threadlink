namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>Calls its <b>Response</b> with the value whenever a <see cref="VaultIntEvent"/> is raised, while enabled.</summary>
    [AddComponentMenu("Threadlink/SOAP/Int Event Listener")]
    public sealed class VaultIntEventListener : VaultEventListener<int, VaultIntEvent> { }
}
