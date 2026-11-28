namespace Threadforge.Threadlink
{
    using UnityEngine;

    /// <summary>A runtime set of GameObjects. Add <see cref="RuntimeSetMember"/> to the objects it tracks.</summary>
    [CreateAssetMenu(menuName = "Threadlink/SOAP/GameObject Set", order = 20)]
    public sealed class GameObjectRuntimeSet : VaultRuntimeSet<GameObject> { }
}
