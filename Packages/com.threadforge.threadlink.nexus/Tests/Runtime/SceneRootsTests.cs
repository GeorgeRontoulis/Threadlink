namespace Threadforge.Threadlink.Tests
{
    using System;
    using System.Collections;
    using System.Runtime.ExceptionServices;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;

    public sealed class SceneRootsTests
    {
        [UnityTest]
        public IEnumerator HidingASceneLeavesRootsThatMovedToAnotherScene()
        {
            var from = SceneManager.CreateScene(nameof(SceneRootsTests) + " From");
            var to = SceneManager.CreateScene(nameof(SceneRootsTests) + " To");
            var previous = SceneManager.GetActiveScene();
            Exception failure = null;
            try
            {
                Check(from, to);
            }
            catch (Exception error)
            {
                failure = error;
            }
            if (previous.IsValid() && previous.isLoaded)
                SceneManager.SetActiveScene(previous);
            var first = SceneManager.UnloadSceneAsync(from);
            var second = SceneManager.UnloadSceneAsync(to);
            while (!first.isDone || !second.isDone)
                yield return null;
            if (failure != null)
                ExceptionDispatchInfo.Capture(failure).Throw();
        }

        private static void Check(Scene from, Scene to)
        {
            var stays = Root("Stays", from, true);
            var moves = Root("Moves", from, true);
            var authoredHidden = Root("Hidden", from, false);
            var roots = new SceneRoots(from, false);

            SceneManager.MoveGameObjectToScene(moves, to);
            roots.SetPresented(false);
            Assert.That(stays.activeSelf, Is.False);
            Assert.That(moves.activeSelf, Is.True, "A root carried into another scene belongs to that scene.");

            roots.SetPresented(true);
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(from), "The presented scene becomes the active scene.");
            Assert.That(stays.activeSelf, Is.True);
            Assert.That(authoredHidden.activeSelf, Is.False, "Roots authored inactive stay inactive.");
            Assert.That(moves.activeSelf, Is.True);
        }

        private static GameObject Root(string name, Scene scene, bool active)
        {
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.SetActive(active);
            return root;
        }
    }
}
