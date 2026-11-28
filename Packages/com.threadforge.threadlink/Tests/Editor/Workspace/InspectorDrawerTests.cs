namespace Threadforge.Threadlink.Editor.Tests
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;
    using NUnit.Framework;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.TestTools;
    using UnityEngine.UIElements;

    public interface IProbeReward { }

    [Serializable]
    public class ProbeCoins : IProbeReward
    {
        public int Amount = 5;
        public string Note = "coins";
    }

    [Serializable]
    public class ProbeGems : IProbeReward
    {
        public int Amount;
        public bool Rare;
    }

    [Serializable]
    public abstract class ProbeAbstractReward : IProbeReward { }

    public class ProbeUnmarkedReward : IProbeReward { }

    [Serializable]
    public class ProbeGenericReward<T> : IProbeReward { }

    /// <summary>One field for each kind of Threadlink drawer in the core.</summary>
    public sealed class DrawerProbe : ScriptableObject
    {
        [SerializeReference, SerializeReferenceButton]
        public IProbeReward Reward = new ProbeCoins();

        [SerializeReference, SerializeReferenceButton]
        public List<IProbeReward> Rewards = new List<IProbeReward> { new ProbeGems(), null };

        [MinMaxRange(0, 10)]
        public Vector2 Range = new Vector2(2, 5);

        [MinMaxRange(0, 10)]
        public Vector2Int Whole = new Vector2Int(1, 4);

        public AnimatorHash Speed = new AnimatorHash("Speed");
        public ContentAssetId Asset;
        public ContentPrefabId Prefab;
        public ContentSceneId Scene;
        public VaultField Field = new VaultField(42);
        [SerializeReference]
        public VaultValue Damage = new VaultValue.Integer(3);

        [SerializeReference]
        public VaultValue Tint = new VaultValue.Color(Color.red);

        [SerializeReference]
        public VaultValue Unchosen;
    }

    /// <summary>Draws a probe's properties through IMGUI, as Odin and other IMGUI inspectors do.</summary>
    internal sealed class ImguiProbeWindow : EditorWindow
    {
        internal SerializedObject Data;
        internal int Drawn;
        internal Exception Error;

        private void OnGUI()
        {
            if (Data == null)
                return;
            try
            {
                Data.Update();
                var property = Data.GetIterator();
                property.NextVisible(true);
                while (property.NextVisible(false))
                {
                    property.isExpanded = true;
                    EditorGUILayout.PropertyField(property, true);
                }
                Data.ApplyModifiedProperties();
                Drawn++;
            }
            catch (ExitGUIException)
            {
                throw;
            }
            catch (Exception error)
            {
                Error = error;
            }
        }
    }

    public class InspectorDrawerTests
    {
        private DrawerProbe probe;

        [SetUp]
        public void SetUp() => probe = ScriptableObject.CreateInstance<DrawerProbe>();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(probe);

        [Test]
        public void EveryThreadlinkPropertyDrawerAlsoDrawsInImgui()
        {
            var drawers = TypeCache.GetTypesWithAttribute<CustomPropertyDrawer>()
                .Where(type => type.Assembly.GetName().Name.StartsWith("Threadforge.Threadlink", StringComparison.Ordinal) && !type.IsAbstract)
                .ToList();
            Assert.That(drawers.Count, Is.GreaterThanOrEqualTo(10));
            foreach (var drawer in drawers)
            {
                var onGui = drawer.GetMethod("OnGUI", new[] { typeof(Rect), typeof(SerializedProperty), typeof(GUIContent) });
                Assert.That(onGui.DeclaringType, Is.Not.EqualTo(typeof(PropertyDrawer)), drawer.FullName + " draws nothing in IMGUI inspectors such as Odin's.");
            }
        }

        [Test]
        public void PickerOffersConcreteSerializableTypesOnly()
        {
            var types = ManagedReferenceTypes.Candidates(typeof(IProbeReward), includeEditorOnly: true);
            Assert.That(types, Is.EquivalentTo(new[] { typeof(ProbeCoins), typeof(ProbeGems) }));
            Assert.That(ManagedReferenceTypes.Candidates(typeof(IProbeReward)), Is.Empty, "types in Editor-only assemblies cannot be serialized into players");
            Assert.That(ManagedReferenceTypes.Label(typeof(ProbeCoins)), Is.EqualTo("Probe Coins"));
            Assert.That(ManagedReferenceTypes.Label(null), Is.EqualTo("None"));
        }

        [Test]
        public void PickerResolvesFieldAndListElementTypes()
        {
            var data = new SerializedObject(probe);
            Assert.That(ManagedReferenceTypes.FieldType(data.FindProperty("Reward")), Is.EqualTo(typeof(IProbeReward)));
            Assert.That(ManagedReferenceTypes.FieldType(data.FindProperty("Rewards.Array.data[1]")), Is.EqualTo(typeof(IProbeReward)));
        }

        [Test]
        public void ChangingTheTypeKeepsSharedValues()
        {
            ((ProbeCoins)probe.Reward).Amount = 7;
            var data = new SerializedObject(probe);
            ManagedReferenceTypes.Assign(data.FindProperty("Reward"), typeof(ProbeGems));
            Assert.That(probe.Reward, Is.TypeOf<ProbeGems>());
            Assert.That(((ProbeGems)probe.Reward).Amount, Is.EqualTo(7), "a field both types have keeps its value");

            data.Update();
            ManagedReferenceTypes.Assign(data.FindProperty("Rewards.Array.data[1]"), typeof(ProbeCoins));
            Assert.That(probe.Rewards[1], Is.TypeOf<ProbeCoins>());
            Assert.That(((ProbeCoins)probe.Rewards[1]).Note, Is.EqualTo("coins"), "a new instance starts with its own defaults");

            data.Update();
            ManagedReferenceTypes.Assign(data.FindProperty("Reward"), null);
            Assert.That(probe.Reward, Is.Null);
        }

        [Test]
        public void PickerShowsTheCurrentTypeAndItsFieldsInUiToolkit()
        {
            var data = new SerializedObject(probe);
            var element = new SerializeReferenceButtonDrawer().CreatePropertyGUI(data.FindProperty("Reward"));
            Assert.That(element.Q<Button>().text, Does.StartWith("Probe Coins"));
            Assert.That(element.Query<UnityEditor.UIElements.PropertyField>().ToList(), Has.Count.EqualTo(2), "Amount and Note");
            var wrong = new SerializeReferenceButtonDrawer().CreatePropertyGUI(data.FindProperty("Range"));
            Assert.That(wrong, Is.TypeOf<HelpBox>());
        }

        [UnityTest]
        public IEnumerator ImguiDrawsEveryFieldWithoutChangingIt()
        {
            string before = EditorJsonUtility.ToJson(probe);
            var window = ScriptableObject.CreateInstance<ImguiProbeWindow>();
            window.Data = new SerializedObject(probe);
            window.position = new Rect(0, 0, 480, 720);
            window.ShowPopup();
            try
            {
                for (int frame = 0; frame < 60 && window.Drawn < 2 && window.Error == null; frame++)
                {
                    window.Repaint();
                    yield return null;
                }
                Assert.That(window.Error, Is.Null, window.Error?.ToString());
                Assert.That(window.Drawn, Is.GreaterThan(0), "the window never drew");
                Assert.That(EditorJsonUtility.ToJson(probe), Is.EqualTo(before), "drawing must not change values");
            }
            finally
            {
                window.Close();
            }
        }
    }
}
