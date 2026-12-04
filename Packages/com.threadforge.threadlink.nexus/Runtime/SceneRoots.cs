namespace Threadforge.Threadlink
{
    using UnityEngine;
    using UnityEngine.SceneManagement;

    /// <summary>
    /// The roots a scene had when it loaded, and whether each shows on presentation. Hiding and showing change only the
    /// roots still in that scene: a root moved into another scene (a player carried into the next level) belongs to that
    /// scene and keeps its state. Presenting also makes the scene the active scene, so new objects are created in it.
    /// </summary>
    internal sealed class SceneRoots
    {
        private readonly Scene scene;
        private readonly GameObject[] roots;
        private readonly bool[] activeOnPresentation;

        internal SceneRoots(Scene scene, bool activateInactiveRoots)
        {
            this.scene = scene;
            roots = scene.GetRootGameObjects();
            activeOnPresentation = new bool[roots.Length];
            for (int i = 0; i < roots.Length; i++)
                activeOnPresentation[i] = activateInactiveRoots || roots[i].activeSelf;
        }

        internal void SetPresented(bool presented)
        {
            for (int i = 0; i < roots.Length; i++)
            {
                var root = roots[i];
                if (root != null && root.scene == scene && root.transform.parent == null)
                    root.SetActive(presented && activeOnPresentation[i]);
            }
            if (presented && scene.IsValid() && scene.isLoaded)
                SceneManager.SetActiveScene(scene);
        }
    }
}
