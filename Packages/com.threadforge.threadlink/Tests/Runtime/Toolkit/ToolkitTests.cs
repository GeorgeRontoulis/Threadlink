namespace Threadforge.Threadlink.Tests
{
    using System;
    using NUnit.Framework;
    using Unity.Collections;
    using Unity.Collections.LowLevel.Unsafe;
    using Unity.Mathematics;
    using UnityEngine;
    using Object = UnityEngine.Object;

    public sealed class ToolkitTests
    {
        [Flags]
        private enum Small : byte
        {
            A = 1,
            B = 2,
            C = 4,
        }

        [Flags]
        private enum Wide : ulong
        {
            Low = 1,
            High = 1UL << 63,
        }

        [Test]
        public void FlagsSetClearAndTestWithoutBoxing()
        {
            var small = Small.A;
            small.SetFlag(Small.C);
            Assert.That(small, Is.EqualTo(Small.A | Small.C));
            small.ClearFlag(Small.A);
            Assert.That(small, Is.EqualTo(Small.C));
            Assert.That(small.HasFlagUnsafe(Small.C | Small.B), Is.True);
            Assert.That(small.HasFlagUnsafe(Small.B), Is.False);
            var wide = Wide.Low;
            wide.SetFlag(Wide.High);
            Assert.That(wide.HasFlagUnsafe(Wide.High), Is.True);
            bool any = false;
            any |= small.HasFlagUnsafe(Small.B);
            using (var measurement = AllocationMeasurement.Start())
            {
                for (int i = 0; i < 100; i++)
                    any |= small.HasFlagUnsafe(Small.B);
                measurement.AssertNoAllocations();
            }
            Assert.That(any, Is.False);
        }

        [Test]
        public void SimilarFloatsCompareWithinARelativeTolerance()
        {
            Assert.That(1f.IsSimilarTo(1f + 1e-7f), Is.True);
            Assert.That(1000f.IsSimilarTo(1000.0005f), Is.True);
            Assert.That(1f.IsSimilarTo(1.01f), Is.False);
            Assert.That(float.NaN.IsSimilarTo(float.NaN), Is.False);
            Assert.That(new Vector3(1, 2, 3).IsSimilarTo(new Vector3(1, 2, 3.0000001f)), Is.True);
        }

        [Test]
        public void DisposeSafelyToleratesUncreatedAndDisposedLists()
        {
            var list = new UnsafeList<int>(4, Allocator.Persistent);
            list.DisposeSafely();
            Assert.That(list.IsCreated, Is.False);
            list.DisposeSafely();
            var never = default(UnsafeList<int>);
            Assert.DoesNotThrow(() => never.DisposeSafely());
        }

        [Test]
        public void CacheSiblingAssignsOnlyAComponentTheObjectHas()
        {
            var host = new GameObject("Toolkit", typeof(BoxCollider));
            try
            {
                Rigidbody body = null;
                BoxCollider box = null;
                host.transform.CacheSibling(ref box);
                host.transform.CacheSibling(ref body);
                Assert.That(box, Is.SameAs(host.GetComponent<BoxCollider>()));
                Assert.That(body, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Ushort2ConvertsAndCompares()
        {
            var cell = new ushort2(3, 65535);
            int2 widened = cell;
            Assert.That(widened, Is.EqualTo(new int2(3, 65535)));
            Assert.That((ushort2)new uint2(3, 65535), Is.EqualTo(cell));
            Assert.That(cell == new ushort2(3, 65535) && cell != ushort2.zero, Is.True);
        }

#if UNITY_EDITOR
        [Serializable]
        private sealed class Holder
        {
            public FieldHashMap<int, string> Map = new FieldHashMap<int, string>();
        }

        [Test]
        public void FieldHashMapSurvivesSerializationAndLooksUpWithoutAllocating()
        {
            var holder = new Holder();
            holder.Map.EditorOnly_Add(1, "one");
            holder.Map.EditorOnly_Add(42, "answer");
            var copy = JsonUtility.FromJson<Holder>(JsonUtility.ToJson(holder));
            Assert.That(copy.Map.Count, Is.EqualTo(2));
            Assert.That(copy.Map.TryGetValue(42, out var value) && value == "answer", Is.True);
            Assert.That(copy.Map.TryGetValue(7, out _), Is.False);
            copy.Map.TryGetValue(42, out _);
            using (var measurement = AllocationMeasurement.Start())
            {
                for (int i = 0; i < 100; i++)
                    copy.Map.TryGetValue(42, out _);
                measurement.AssertNoAllocations();
            }
        }
#endif

        private sealed class Behaviour : SceneBehaviour
        {
            public void Validate() => OnValidate();
        }

        [Test]
        public void SceneBehaviourCachesItsTransformAndDiscardsItsObject()
        {
            var host = new GameObject("Scene behaviour");
            var behaviour = host.AddComponent<Behaviour>();
            behaviour.Validate();
            Assert.That(behaviour.CachedTransform, Is.SameAs(host.transform));
            Object.DestroyImmediate(host);
        }

        [Test]
        public void AnimationEventsReceiverForwardsEachKind()
        {
            var host = new GameObject("Receiver", typeof(Animator));
            try
            {
                var receiver = host.AddComponent<AnimationEventsReceiver>();
                float received = 0;
                string text = null;
                receiver.OnFloatReceived += (animator, value) => received = value;
                receiver.OnStringReceived += (animator, value) => text = value;
                receiver.ReceiveFloat(2.5f);
                receiver.ReceiveString("step");
                Assert.That(received, Is.EqualTo(2.5f));
                Assert.That(text, Is.EqualTo("step"));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
