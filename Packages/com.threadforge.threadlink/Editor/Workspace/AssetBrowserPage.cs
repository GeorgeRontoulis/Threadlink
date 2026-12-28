namespace Threadforge.Threadlink.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using UnityEditor;
    using UnityEditor.UIElements;
    using UnityEngine;
    using UnityEngine.UIElements;
    using Object = UnityEngine.Object;

    /// <summary>
    /// A Workspace page that lists every asset of one type in the project and edits the selected one beside the list,
    /// like the Vault page: a filter, groups, <b>New</b>, and Ping, Duplicate and Delete in each entry's context menu.
    /// Derive from it to give a kind of designer asset (audio cues, a game's own data) its own page.
    /// </summary>
    /// <typeparam name="T">The asset type listed; subclasses are listed too.</typeparam>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public abstract class AssetBrowserPage<T> : WorkspacePage
        where T : ScriptableObject
    {
        private static readonly Dictionary<Type, Object> selection = new Dictionary<Type, Object>();
        private static readonly Dictionary<Type, string> filters = new Dictionary<Type, string>();
        private WorkspaceContext context;
        private List<T> assets;
        private ScrollView list,
            detail;
        private Label summary;

        /// <summary>Text shown above the list: what these assets are and where the game uses them.</summary>
        protected virtual string Description => null;

        /// <summary>The folder <b>New</b> creates assets in when none is selected; null hides <b>New</b>.</summary>
        protected virtual string NewAssetFolder => null;

        /// <summary>The group an asset is listed under. Defaults to its type.</summary>
        protected virtual string GroupOf(T asset) => ObjectNames.NicifyVariableName(asset.GetType().Name);

        /// <summary>Adds controls above the list, such as buttons that open related settings.</summary>
        protected virtual void AddHeader(VisualElement header, WorkspaceContext context) { }

        /// <summary>Adds rows above the selected asset's Inspector, such as its validation state.</summary>
        protected virtual void AddDetails(VisualElement details, T asset, WorkspaceContext context) { }

        /// <summary>The selected asset, if it is still in the project.</summary>
        protected T Selected => selection.TryGetValue(GetType(), out var chosen) ? chosen as T : null;

        /// <summary>Every <typeparamref name="T"/> under Assets, by path.</summary>
        public static List<T> FindAssets() =>
            AssetDatabase
                .FindAssets("t:" + typeof(T).Name, new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct()
                .OrderBy(path => path, StringComparer.Ordinal)
                .SelectMany(AssetDatabase.LoadAllAssetsAtPath)
                .OfType<T>()
                .ToList();

        /// <summary>Opens this page in the Workspace with <paramref name="asset"/> selected.</summary>
        protected static void Reveal<TPage>(T asset)
            where TPage : AssetBrowserPage<T>
        {
            selection[typeof(TPage)] = asset;
            WorkspaceWindow.Open().Show(typeof(TPage));
        }

        /// <inheritdoc />
        public override VisualElement CreateContent(WorkspaceContext context)
        {
            this.context = context;
            assets = FindAssets();
            if (Selected != null && !assets.Contains(Selected))
                selection.Remove(GetType());

            var page = new VisualElement { style = { flexGrow = 1 } };
            if (!string.IsNullOrEmpty(Description))
                page.Add(WorkspaceUI.Text(Description));
            var header = new VisualElement();
            AddHeader(header, context);
            page.Add(header);

            var root = new VisualElement { style = { flexDirection = FlexDirection.Row, flexGrow = 1 } };
            var left = new VisualElement { style = { width = 280, minWidth = 200, flexShrink = 0, marginRight = 10 } };
            var toolbar = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, marginBottom = 4 } };
            var search = new TextField { value = Filter, tooltip = "Show assets whose name, group or folder contains this text." };
            search.style.flexGrow = 1;
            search.RegisterValueChangedCallback(change =>
            {
                filters[GetType()] = change.newValue ?? string.Empty;
                Fill();
            });
            toolbar.Add(search);
            if (NewAssetFolder != null)
            {
                var create = new Button(Create) { text = "New", tooltip = "Create one beside the selected asset, or in " + NewAssetFolder + "." };
                toolbar.Add(create);
            }
            left.Add(toolbar);
            list = new ScrollView { style = { flexGrow = 1 } };
            left.Add(list);
            summary = new Label();
            summary.AddToClassList("tl-text");
            left.Add(summary);
            root.Add(left);

            detail = new ScrollView { style = { flexGrow = 1 } };
            root.Add(detail);
            page.Add(root);

            Fill();
            Show();
            return page;
        }

        private string Filter => filters.TryGetValue(GetType(), out var filter) ? filter : string.Empty;

        private bool Matches(T asset)
        {
            string filter = Filter;
            return filter.Length == 0
                || asset.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                || (GroupOf(asset) ?? string.Empty).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                || AssetDatabase.GetAssetPath(asset).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void Fill()
        {
            list.Clear();
            int shown = 0;
            foreach (var group in assets.Where(asset => asset != null && Matches(asset)).GroupBy(asset => GroupOf(asset) ?? string.Empty).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                if (group.Key.Length > 0)
                {
                    var heading = new Label(group.Key.ToUpperInvariant());
                    heading.AddToClassList("tl-group");
                    list.Add(heading);
                }
                foreach (var asset in group.OrderBy(a => a.name, StringComparer.OrdinalIgnoreCase))
                {
                    var target = asset;
                    shown++;
                    var item = new VisualElement { tooltip = AssetDatabase.GetAssetPath(asset) };
                    item.AddToClassList("tl-nav");
                    item.EnableInClassList("tl-nav--selected", asset == Selected);
                    item.Add(new Label(asset.name));
                    item.RegisterCallback<ClickEvent>(_ =>
                    {
                        selection[GetType()] = target;
                        foreach (var other in list.Query(className: "tl-nav").ToList())
                            other.RemoveFromClassList("tl-nav--selected");
                        item.AddToClassList("tl-nav--selected");
                        Show();
                    });
                    item.AddManipulator(new ContextualMenuManipulator(menu =>
                    {
                        menu.menu.AppendAction("Ping", _ => context.Select(target));
                        menu.menu.AppendAction("Duplicate", _ => Duplicate(target));
                        menu.menu.AppendAction("Delete…", _ => Delete(target));
                    }));
                    list.Add(item);
                }
            }
            if (shown == 0)
                list.Add(WorkspaceUI.Text(assets.Count == 0 ? "None in the project yet." : "Nothing matches the filter."));
            summary.text = assets.Count + " asset(s).";
        }

        private void Show()
        {
            detail.Clear();
            var target = Selected;
            if (target == null)
            {
                detail.Add(WorkspaceUI.Text("Select one to edit it here."));
                return;
            }
            detail.Add(WorkspaceUI.Heading(target.name));
            detail.Add(WorkspaceUI.Row(ObjectNames.NicifyVariableName(target.GetType().Name), AssetDatabase.GetAssetPath(target), "Ping", () => context.Select(target)));
            AddDetails(detail, target, context);
            var inspector = new InspectorElement(target);
            inspector.style.marginTop = 6;
            detail.Add(inspector);
        }

        private void Create()
        {
            var selected = Selected;
            string folder = selected != null ? Path.GetDirectoryName(AssetDatabase.GetAssetPath(selected))?.Replace('\\', '/') : NewAssetFolder;
            AssetLocations.EnsureFolder(folder);
            var asset = ScriptableObject.CreateInstance<T>();
            string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/New " + ObjectNames.NicifyVariableName(typeof(T).Name) + ".asset");
            AssetDatabase.CreateAsset(asset, path);
            selection[GetType()] = asset;
            WorkspaceWindow.Refresh();
        }

        private void Duplicate(T source)
        {
            string from = AssetDatabase.GetAssetPath(source);
            string to = AssetDatabase.GenerateUniqueAssetPath(from);
            if (!AssetDatabase.CopyAsset(from, to))
                return;
            selection[GetType()] = AssetDatabase.LoadAssetAtPath<T>(to);
            WorkspaceWindow.Refresh();
        }

        private void Delete(T asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            if (!EditorUtility.DisplayDialog("Delete " + ObjectNames.NicifyVariableName(typeof(T).Name), $"Move {path} to the trash? Anything that references it loses the reference.", "Delete", "Cancel"))
                return;
            if (Selected == asset)
                selection.Remove(GetType());
            AssetDatabase.MoveAssetToTrash(path);
            WorkspaceWindow.Refresh();
        }
    }
}
