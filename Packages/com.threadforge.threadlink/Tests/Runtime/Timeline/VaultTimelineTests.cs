namespace Threadforge.Threadlink.Tests
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.Playables;
    using UnityEngine.TestTools;
    using UnityEngine.Timeline;
    using Object = UnityEngine.Object;

    public class VaultTimelineTests
    {
        private static readonly VaultField DoorOpen = new VaultField(801);
        private static readonly VaultField Mood = new VaultField(802);
        private static readonly VaultField Name = new VaultField(803);
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Destroy()
        {
            foreach (var item in created)
                if (item != null)
                    Object.DestroyImmediate(item);
            created.Clear();
        }

        private Vault Scene()
        {
            var vault = ScriptableObject.CreateInstance<Vault>();
            vault.name = "Castle";
            created.Add(vault);
            vault.SetAuthored(DoorOpen, false, VaultFieldPersistence.Runtime);
            vault.SetAuthored(Mood, 0, VaultFieldPersistence.Runtime);
            vault.SetAuthored(Name, "Castle");
            return vault;
        }

        private VaultMarker Marker(params (VaultField field, object value)[] changes)
        {
            var marker = ScriptableObject.CreateInstance<VaultMarker>();
            created.Add(marker);
            foreach (var (field, value) in changes)
                marker.Add(field, VaultValue.Of(value));
            return marker;
        }

        private VaultReceiver Receiver(Vault vault)
        {
            var host = new GameObject("Vault receiver");
            created.Add(host);
            var receiver = host.AddComponent<VaultReceiver>();
            receiver.Vault = vault;
            return receiver;
        }

        [Test]
        public void MarkersSetRuntimeFieldsOfTheReceiversVault()
        {
            var castle = Scene();
            var receiver = Receiver(castle);
            var marker = Marker((DoorOpen, true), (Mood, 3));
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            receiver.OnNotify(default, marker, null);
            Assert.That(castle.Get<bool>(DoorOpen), Is.True);
            Assert.That(castle.Get<int>(Mood), Is.EqualTo(3));
            Assert.That(marker.Count, Is.EqualTo(2));
        }

        [Test]
        public void MarkersSetAnAssignedInstanceInstead()
        {
            var castle = Scene();
            var receiver = Receiver(castle);
            var marker = Marker((Mood, 5));
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            var instance = castle.CreateInstance();
            receiver.Instance = instance;
            receiver.OnNotify(default, marker, null);
            Assert.That(instance.Get<int>(Mood), Is.EqualTo(5));
            Assert.That(castle.Get<int>(Mood), Is.Zero);
            instance.Dispose();
            receiver.OnNotify(default, marker, null);
            Assert.That(castle.Get<int>(Mood), Is.EqualTo(5), "with the instance ended, markers set the Vault");
            Assert.That(marker.ApplyTo(castle.CreateInstance()), Is.EqualTo(1));
        }

        [Test]
        public void MarkersReportValuesTheyCannotSetAndApplyTheRest()
        {
            var castle = Scene();
            var marker = Marker((Name, "Ruin"), (Mood, "angry"), (new VaultField(999), 1), (DoorOpen, true));
            using var core = Threadlink.DeployIsolated(typeof(Iris), typeof(VaultAPI));
            LogAssert.Expect(LogType.Error, new Regex("Authored"));
            LogAssert.Expect(LogType.Error, new Regex("String"));
            LogAssert.Expect(LogType.Error, new Regex("has no"));
            Assert.That(marker.ApplyTo(castle), Is.EqualTo(1));
            Assert.That(castle.Get<bool>(DoorOpen), Is.True);
            Assert.That(castle.Get<string>(Name), Is.EqualTo("Castle"));
        }

        [Test]
        public void MarkersChangeNothingWithoutASession()
        {
            var castle = Scene();
            var receiver = Receiver(castle);
            using var core = Threadlink.DeployIsolated(typeof(Iris));
            receiver.OnNotify(default, Marker((DoorOpen, true)), null);
            Assert.That(castle.Get<bool>(DoorOpen), Is.False, "previewing a timeline in Edit mode changes nothing");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PlayingATimelineFiresItsMarkers()
        {
            if (!Application.isPlaying || !VaultAPI.TryGetSingleton(out _))
                Assert.Inconclusive("Timeline playback needs Play mode with a Threadlink session.");
            var castle = Scene();
            var receiver = Receiver(castle);
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            created.Add(timeline);
            var track = timeline.CreateTrack<VaultTrack>(null, "Vault");
            var marker = track.CreateMarker<VaultMarker>(0.02);
            created.Add(track);
            created.Add(marker);
            marker.Add(Mood, VaultValue.Of(7));
            var director = receiver.gameObject.AddComponent<PlayableDirector>();
            director.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.playableAsset = timeline;
            director.SetGenericBinding(track, receiver);
            int heard = 0;
            using var token = castle.Subscribe<int>(Mood, receiver, _ => heard++);
            director.Play();
            float started = Time.realtimeSinceStartup;
            while (heard == 0 && Time.realtimeSinceStartup - started < 3f)
                yield return null;
            director.Stop();
            Assert.That(castle.Get<int>(Mood), Is.EqualTo(7));
            castle.ResetAll();
        }
    }
}
