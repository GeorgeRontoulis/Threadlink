namespace Threadforge.Threadlink.Showcase.Demos
{
    using Cysharp.Threading.Tasks;
    using System;
    using System.Threading;
    using UnityEngine;
    using UnityEngine.UIElements;

    /// <summary>Vaults: designer-built fields that are tuning data or game state, and typed definitions prepared into immutable values.</summary>
    public sealed class VaultDemo : ShowcaseDemo
    {
        /// <summary>The prepared value code uses: immutable.</summary>
        public sealed class EnemyStats
        {
            /// <summary>Creates the value.</summary>
            public EnemyStats(string name, int health, float speed)
            {
                Name = name;
                Health = health;
                Speed = speed;
            }

            /// <summary>Display name.</summary>
            public string Name { get; }

            /// <summary>Hit points.</summary>
            public int Health { get; }

            /// <summary>Meters per second.</summary>
            public float Speed { get; }
        }

        /// <summary>The asset designers edit.</summary>
        public sealed class EnemyDefinition : VaultAsset<EnemyStats>
        {
            /// <summary>Display name.</summary>
            [Tooltip("Name shown in game.")]
            public string DisplayName = "Slime";

            /// <summary>Hit points.</summary>
            [Min(1)]
            [Tooltip("Starting hit points.")]
            public int Health = 30;

            /// <summary>Meters per second.</summary>
            [Tooltip("Movement speed in meters per second.")]
            public float Speed = 2;

            public override Guid Schema => new Guid("8a1f2c3d-4e5f-4061-8273-94a5b6c7d8e9");

            public override int SchemaVersion => 1;

            protected override EnemyStats BuildRuntime(VaultContext context)
            {
                if (Health < 1)
                    throw new InvalidOperationException("Health must be positive.");
                return new EnemyStats(DisplayName, Health, Speed);
            }
        }

        private EnemyDefinition slime;
        private Vault goblin;
        private VaultInstance second;
        private SubscriptionToken healthShown;

        public override string Title => "Vault";

        public override string Summary =>
            "A Vault holds one entity's fields: Authored tuning data that is read-only at runtime, and Runtime game state that code sets, listens to, saves and gives each entity its own copy of, starting fresh every session. Typed definitions are prepared once into immutable values with VaultAPI.Get.";

        public override string[] Packages => new[] { "core" };

        private EnemyDefinition Slime()
        {
            if (slime == null)
            {
                slime = ScriptableObject.CreateInstance<EnemyDefinition>();
                slime.name = "Slime";
            }
            return slime;
        }

        private Vault Goblin() => goblin != null ? goblin : goblin = ShowcaseVaults.Creature("Goblin");

        public override void Build(VisualElement panel, ShowcaseContext context)
        {
            var creature = Goblin();
            var health = Value();
            void Show(int value) => health.text = $"Goblin: {value} health (authored {creature.Find(ShowcaseVaults.Health).BoxedValue}), {creature.Get<int>(ShowcaseVaults.Damage)} damage";
            Show(creature.Get<int>(ShowcaseVaults.Health));
            healthShown.Dispose();
            healthShown = creature.Subscribe<int>(ShowcaseVaults.Health, Show);
            panel.Add(health);
            panel.Add(Row(
                Action(context, "Hit the goblin", () => creature.Set(ShowcaseVaults.Health, Mathf.Max(0, creature.Get<int>(ShowcaseVaults.Health) - 7))),
                Action(context, "Try to change Damage", () => context.Log(creature.TrySet(ShowcaseVaults.Damage, 99) ? "Damage changed" : "Damage is Authored: read-only at runtime")),
                Action(context, "Save and restore", () =>
                {
                    var saved = creature.Capture();
                    creature.ResetAll();
                    var result = creature.Restore(saved);
                    context.Log($"Captured {saved.Count} changed field(s); restored {result.Restored}");
                }),
                Action(context, "Second goblin", () =>
                {
                    second ??= creature.CreateInstance();
                    second.Set(ShowcaseVaults.Health, second.Get<int>(ShowcaseVaults.Health) - 1);
                    context.Log($"The second goblin has its own health: {second.Get<int>(ShowcaseVaults.Health)}");
                })
            ));

            var stats = VaultAPI.Get(Slime());
            panel.Add(Value($"Typed definition {stats.Name}: {stats.Health} health, {stats.Speed} m/s"));
            panel.Add(Row(Action(context, "Prepare again", () => context.Log("Same prepared value: " + ReferenceEquals(stats, VaultAPI.Get(Slime()))))));
        }

        public override UniTask SmokeAsync(ShowcaseContext context, CancellationToken token)
        {
            var stats = VaultAPI.Get(Slime());
            Check(stats.Name == "Slime" && stats.Health == 30, "the prepared value carries the authored data");
            Check(ReferenceEquals(stats, VaultAPI.Get(Slime())), "a definition is prepared once per session");

            var creature = Goblin();
            int heard = 0;
            using (creature.Subscribe<int>(ShowcaseVaults.Health, _ => heard++))
                creature.Set(ShowcaseVaults.Health, 12);
            Check(creature.Get<int>(ShowcaseVaults.Health) == 12 && heard == 1, "a Runtime field changes and its listeners hear it");
            Check(!creature.TrySet(ShowcaseVaults.Damage, 1), "an Authored field is read-only at runtime");
            var saved = creature.Capture();
            creature.ResetAll();
            Check(creature.Get<int>(ShowcaseVaults.Health) == 30, "resetting returns the authored value");
            creature.Restore(saved);
            Check(creature.Get<int>(ShowcaseVaults.Health) == 12, "a snapshot restores the changed field");
            using (var instance = creature.CreateInstance())
                Check(instance.Get<int>(ShowcaseVaults.Health) == 30, "an instance starts from the authored value");
            creature.ResetAll();
            return UniTask.CompletedTask;
        }

        public override void Dispose()
        {
            healthShown.Dispose();
            second?.Dispose();
            if (goblin != null)
                UnityEngine.Object.Destroy(goblin);
            if (slime != null)
                UnityEngine.Object.Destroy(slime);
        }
    }
}
