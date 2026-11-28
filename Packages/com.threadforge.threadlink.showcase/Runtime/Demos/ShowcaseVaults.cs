namespace Threadforge.Threadlink.Showcase.Demos
{
    using UnityEngine;

    /// <summary>
    /// Stands in for Vault assets that designers author in the Inspector (Create ▸ Threadlink ▸ Vault), so the gallery
    /// needs no project assets. Game code never authors Vaults: it reads the assets designers made and sets their
    /// Runtime fields.
    /// </summary>
    internal static class ShowcaseVaults
    {
        // Field IDs of the demos. A project generates its own as VaultFields.Name from an ID domain.
        internal static readonly VaultField Health = new VaultField(-9001);
        internal static readonly VaultField Damage = new VaultField(-9002);
        internal static readonly VaultField Name = new VaultField(-9003);

        /// <summary>A Vault like one a designer makes: Health (Runtime, 30), Damage (Authored, 4) and Name (Authored).</summary>
        internal static Vault Creature(string name, int health = 30, int damage = 4)
        {
            var vault = ScriptableObject.CreateInstance<Vault>();
            vault.name = name;
            vault.SetAuthored(Health, health, VaultFieldPersistence.Runtime);
            vault.SetAuthored(Damage, damage);
            vault.SetAuthored(Name, name);
            return vault;
        }
    }
}
