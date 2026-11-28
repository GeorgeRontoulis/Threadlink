namespace Threadforge.Threadlink.Showcase.Demos
{
    using Cysharp.Threading.Tasks;
    using System.Collections.Generic;
    using System.Threading;
    using UnityEngine;
    using UnityEngine.UIElements;

    /// <summary>The SOAP workflow: Vault fields as variables, an event channel, a runtime set and a binding, wired without code references between parts.</summary>
    public sealed class SoapDemo : ShowcaseDemo
    {
        private readonly List<Object> owned = new List<Object>();
        private Vault player;
        private VaultIntEvent damaged;
        private GameObjectRuntimeSet enemies;
        private VaultTextBinding healthText;
        private VaultIntEventListener damageListener;
        private VaultReference<int> hitStrength;

        public override string Title => "SOAP";

        public override string Summary =>
            "An optional ScriptableObject architecture on Vaults: a Vault's Runtime fields are the variables, a VaultReference is a constant or a Vault field, event channels and runtime sets are assets, and binding and listener components wire them in the Inspector. All runtime state lives in the session, so nothing carries over between Play sessions.";

        public override string[] Packages => new[] { "core", "soap" };

        private T Own<T>(T asset)
            where T : Object
        {
            owned.Add(asset);
            return asset;
        }

        // Assets a designer would create and wire in the Inspector.
        private void Prepare(ShowcaseContext context)
        {
            if (player != null)
                return;
            player = Own(ShowcaseVaults.Creature("Player", health: 100));
            damaged = Own(ScriptableObject.CreateInstance<VaultIntEvent>());
            damaged.name = "Player Damaged";
            enemies = Own(ScriptableObject.CreateInstance<GameObjectRuntimeSet>());
            enemies.name = "Enemies";
            hitStrength = new VaultReference<int>(player, ShowcaseVaults.Damage);

            var host = Own(new GameObject("SOAP demo"));
            host.transform.SetParent(context.Host.transform, false);
            host.SetActive(false);
            damageListener = host.AddComponent<VaultIntEventListener>();
            damageListener.Channel = damaged;
            damageListener.Response.AddListener(TakeDamage);
            healthText = host.AddComponent<VaultTextBinding>();
            healthText.Vault = player;
            healthText.Field = ShowcaseVaults.Health;
            healthText.Format = "Player health: {0}";
            host.SetActive(true);
        }

        private void TakeDamage(int amount) => player.Set(ShowcaseVaults.Health, Mathf.Max(0, player.Get<int>(ShowcaseVaults.Health) - amount));

        public override void Build(VisualElement panel, ShowcaseContext context)
        {
            Prepare(context);
            var health = Value();
            healthText.Changed.RemoveAllListeners();
            healthText.Changed.AddListener(text => health.text = text);
            health.text = "Player health: " + player.Get<int>(ShowcaseVaults.Health);
            var count = Value("Enemies: " + enemies.Count);
            panel.Add(health);
            panel.Add(count);
            panel.Add(Row(
                Action(context, "Raise Player Damaged", () => damaged.Raise(hitStrength.Value)),
                Action(context, "Spawn enemy", () =>
                {
                    var enemy = Own(new GameObject("Enemy " + (enemies.Count + 1)));
                    enemy.transform.SetParent(context.Host.transform, false);
                    enemy.AddComponent<RuntimeSetMember>().Set = enemies;
                    count.text = "Enemies: " + enemies.Count;
                }),
                Action(context, "Defeat an enemy", () =>
                {
                    if (enemies.Count > 0)
                        Object.Destroy(enemies[enemies.Count - 1]);
                    context.Log("A destroyed enemy leaves the set when it is disabled.");
                    count.text = "Enemies: " + System.Math.Max(0, enemies.Count - 1);
                }),
                Action(context, "Heal", () => player.Reset(ShowcaseVaults.Health))
            ));
        }

        public override UniTask SmokeAsync(ShowcaseContext context, CancellationToken token)
        {
            Prepare(context);
            string shown = null;
            healthText.Changed.AddListener(text => shown = text);
            damaged.Raise(hitStrength.Value);
            Check(player.Get<int>(ShowcaseVaults.Health) == 96, "the listener component answers the channel and sets the variable");
            Check(shown == "Player health: 96", "the binding shows the variable as it changes");
            var enemy = Own(new GameObject("Smoke enemy"));
            enemy.AddComponent<RuntimeSetMember>().Set = enemies;
            Check(enemies.Count == 1 && enemies[0] == enemy, "a member joins its runtime set while enabled");
            enemy.SetActive(false);
            Check(enemies.Count == 0, "a disabled member leaves the set");
            Check(damaged.ListenerCount == 1, "the channel's listener is in the session");
            player.ResetAll();
            return UniTask.CompletedTask;
        }

        public override void Dispose()
        {
            foreach (var item in owned)
                if (item != null)
                    Object.Destroy(item);
            owned.Clear();
            player = null;
        }
    }
}
