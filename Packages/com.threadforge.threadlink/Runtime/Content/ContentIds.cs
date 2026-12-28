namespace Threadforge.Threadlink
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using UnityEngine;

    // Content IDs, one per load strategy. Each is a mapped Addressables entry, generated as ContentAssets.Group.Name,
    // ContentPrefabs.Group.Name and ContentScenes.Group.Name from the Content mapping (Threadlink ▸ Workspace ▸ Content).
    // The value derives from the entry's asset GUID and never changes, so serialized fields and saves stay valid when an
    // asset is renamed, moved or regrouped. Fields of these types show a dropdown of the mapped entries.

    /// <summary>A mapped asset of any <see cref="UnityEngine.Object"/> type: a sprite, clip, cue, material or your own asset.</summary>
    [Serializable]
    public struct ContentAssetId : IEquatable<ContentAssetId>
    {
        [SerializeField]
        private int value;

        /// <summary>An ID by value. Generated code calls this.</summary>
        public ContentAssetId(int value) => this.value = value;

        /// <summary>The stable value; zero is none.</summary>
        public int Value => value;

        /// <summary>Whether the ID names an asset.</summary>
        public bool IsAssigned => value != 0;

        internal Guid Identity => ContentIdentity.Of(ContentKind.Asset, value);

        /// <inheritdoc />
        public bool Equals(ContentAssetId other) => value == other.value;

        /// <inheritdoc />
        public override bool Equals(object other) => other is ContentAssetId id && Equals(id);

        /// <inheritdoc />
        public override int GetHashCode() => value;

        /// <summary>The mapped entry's name, in the Editor and development builds. See <see cref="ContentNames"/>.</summary>
        public bool TryGetName(out string name) => ContentNames.TryGetName(ContentKind.Asset, value, out name);

        /// <summary>The mapped entry's name where one is registered (see <see cref="ContentNames"/>), else "Asset" and the value.</summary>
        public override string ToString() => ContentNames.TryGetName(ContentKind.Asset, value, out var name) ? name : "Asset " + value;
    }

    /// <summary>A mapped prefab. It loads or instantiates as a GameObject, or as one of its root components.</summary>
    [Serializable]
    public struct ContentPrefabId : IEquatable<ContentPrefabId>
    {
        [SerializeField]
        private int value;

        /// <summary>An ID by value. Generated code calls this.</summary>
        public ContentPrefabId(int value) => this.value = value;

        /// <summary>The stable value; zero is none.</summary>
        public int Value => value;

        /// <summary>Whether the ID names a prefab.</summary>
        public bool IsAssigned => value != 0;

        internal Guid Identity => ContentIdentity.Of(ContentKind.Prefab, value);

        /// <inheritdoc />
        public bool Equals(ContentPrefabId other) => value == other.value;

        /// <inheritdoc />
        public override bool Equals(object other) => other is ContentPrefabId id && Equals(id);

        /// <inheritdoc />
        public override int GetHashCode() => value;

        /// <summary>The mapped entry's name, in the Editor and development builds. See <see cref="ContentNames"/>.</summary>
        public bool TryGetName(out string name) => ContentNames.TryGetName(ContentKind.Prefab, value, out name);

        /// <summary>The mapped entry's name where one is registered (see <see cref="ContentNames"/>), else "Prefab" and the value.</summary>
        public override string ToString() => ContentNames.TryGetName(ContentKind.Prefab, value, out var name) ? name : "Prefab " + value;
    }

    /// <summary>A mapped Addressables scene. It loads additively as a SceneInstance; Nexus transitions to it.</summary>
    [Serializable]
    public struct ContentSceneId : IEquatable<ContentSceneId>
    {
        [SerializeField]
        private int value;

        /// <summary>An ID by value. Generated code calls this.</summary>
        public ContentSceneId(int value) => this.value = value;

        /// <summary>The stable value; zero is none.</summary>
        public int Value => value;

        /// <summary>Whether the ID names a scene.</summary>
        public bool IsAssigned => value != 0;

        internal Guid Identity => ContentIdentity.Of(ContentKind.Scene, value);

        /// <inheritdoc />
        public bool Equals(ContentSceneId other) => value == other.value;

        /// <inheritdoc />
        public override bool Equals(object other) => other is ContentSceneId id && Equals(id);

        /// <inheritdoc />
        public override int GetHashCode() => value;

        /// <summary>The mapped entry's name, in the Editor and development builds. See <see cref="ContentNames"/>.</summary>
        public bool TryGetName(out string name) => ContentNames.TryGetName(ContentKind.Scene, value, out name);

        /// <summary>The mapped entry's name where one is registered (see <see cref="ContentNames"/>), else "Scene" and the value.</summary>
        public override string ToString() => ContentNames.TryGetName(ContentKind.Scene, value, out var name) ? name : "Scene " + value;
    }

    /// <summary>The load strategy of a mapped Addressables entry.</summary>
    public enum ContentKind : byte
    {
        /// <summary>Any asset, loaded as its type or a base type.</summary>
        Asset = 1,

        /// <summary>A prefab, loaded or instantiated as a GameObject or one of its root components.</summary>
        Prefab = 2,

        /// <summary>A scene, loaded additively as a SceneInstance.</summary>
        Scene = 3,
    }

    /// <summary>
    /// Names of mapped content IDs, for <c>ToString</c>, logs and test messages. The generated <c>ContentAssets</c>,
    /// <c>ContentPrefabs</c> and <c>ContentScenes</c> register their entries' asset names in the Editor and in development
    /// builds. Release builds carry no names: an ID then prints its kind and value.
    /// </summary>
    // Generated ID names describe the loaded code and are safe to reuse between sessions.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ContentNames
    {
        private static readonly Dictionary<long, string> names = new Dictionary<long, string>();

        /// <summary>Registers names for <paramref name="values"/>, replacing earlier ones. Generated code calls this.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Register(ContentKind kind, int[] values, string[] entryNames)
        {
            if (values == null)
                throw new ArgumentNullException(nameof(values));
            if (entryNames == null)
                throw new ArgumentNullException(nameof(entryNames));
            if (values.Length != entryNames.Length)
                throw new ArgumentException("Every value needs one name.", nameof(entryNames));
            for (int i = 0; i < values.Length; i++)
                if (values[i] != 0 && !string.IsNullOrEmpty(entryNames[i]))
                    names[Key(kind, values[i])] = entryNames[i];
        }

        /// <summary>The registered name of an ID, if any.</summary>
        public static bool TryGetName(ContentKind kind, int value, out string name)
        {
            if (value != 0 && names.TryGetValue(Key(kind, value), out name))
                return true;
            name = null;
            return false;
        }

        private static long Key(ContentKind kind, int value) => ((long)kind << 32) | (uint)value;
    }

    internal static class ContentIdentity
    {
        // Request identities for diagnostics and scene residency: unique per kind and value, computed without hashing.
        internal static Guid Of(ContentKind kind, int value) => new Guid(value, (short)kind, 0x7468, 0x54, 0x4C, 0x43, 0x4F, 0x4E, 0x54, 0x45, 0x4E);
    }
}
