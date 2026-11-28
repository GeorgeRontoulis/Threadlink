namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>Calls its <b>Response</b> with the value whenever a <see cref="VaultFloatEvent"/> is raised, while enabled.</summary>
    [AddComponentMenu("Threadlink/SOAP/Float Event Listener")]
    public sealed class VaultFloatEventListener : VaultEventListener<float, VaultFloatEvent> { }
}
