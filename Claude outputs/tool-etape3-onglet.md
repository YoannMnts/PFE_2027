# Tool AnimationConnector — étape 3 : l'onglet

Rien n'est encore écrit sur ton PC. Tout est dans `Assets/_Project/Scripts/Editor/Tools/AnimationConnector/`.

| Fichier | Action |
|---|---|
| `AnimationConnectorTool.cs` | réécrit : la liste des assets, le choix du personnage, et le panneau du package |
| `AnimationConnectorCategory.cs` | sort du `#if false`, petites simplifications |
| `AnimationConnectorTool.uss` | allégé : les styles de la timeline sont dans le package |
| `AnimationConnectorPropertyPaths.cs`, `AnimationConnectorStage.cs`, `TimeWindowTrack.cs`, `FrameEventTrack.cs` | supprimés, avec leur `.meta` |

## `AnimationConnectorTool.cs`

```csharp
using System;
using System.Collections.Generic;
using AnimationConnector.Editor;
using UnityEditor;
using UnityEngine.UIElements;
using PFE.Core.ConnectAnimations;
using PFE.Editor.Tools.Animation;

namespace PFE.Editor.Tools.AnimationConnector
{
    // Animation Connector tab: one sub-tab per AnimationData type (Attack, Pushback...), each listing its assets with an
    // "Edit" button. While a data is edited, the panel of the AnimationConnector package takes the place of the lists.
    public sealed class AnimationConnectorTool : IEditorTool
    {
        private const string BROWSER_STYLE_PATH = "Assets/_Project/Scripts/Editor/DatabaseBrowser/DatabaseBrowser.uss";
        private const string STYLE_PATH = "Assets/_Project/Scripts/Editor/Tools/AnimationConnector/AnimationConnectorTool.uss";
        private const string SEARCH_ROOT = "Assets/_Project";
        private const string SELECTED_CATEGORY_SESSION_KEY = "PFE.Editor.AnimationConnector.SelectedCategoryTitle";
        private const string PREVIEW_PROFILE_PREFS_KEY = "PFE.Editor.AnimationConnector.PreviewProfile.";

        public string DisplayName => "Animation Connector";
        public string Icon => "⚔";
        public int Order => 40;

        // Found automatically: a new branch of AnimationData gets its tab without touching the tool
        private readonly AnimationConnectorCategory[] categories = AnimationConnectorCategory.CreateForEveryType();

        private readonly VisualElement root = new();
        private readonly VisualElement browsers = new();
        private readonly AnimationConnectorPanel panel = new();

        private readonly List<Button> categoryButtons = new();
        private readonly List<VisualElement> categoryContents = new();
        private int selectedCategory;

        public VisualElement BuildUI()
        {
            root.AddToClassList("attack-tool");
            StyleSheetLoader.Load(root, BROWSER_STYLE_PATH);
            StyleSheetLoader.Load(root, STYLE_PATH);

            BuildBrowsers();
            root.Add(browsers);

            panel.OnEditingChanged += ShowPanel;
            root.Add(panel);

            // The panel tells by itself if a data is already being edited (window reopened, recompile)
            ShowPanel(false);
            return root;
        }

        public void OnActivated() => categories[selectedCategory].Reload();

        public void OnDeactivated() => panel.StopPlayback();

        private void ShowPanel(bool isEditing)
        {
            browsers.style.display = isEditing ? DisplayStyle.None : DisplayStyle.Flex;
            panel.style.display = isEditing ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // ---------------------------------------------------------------- sub-tabs

        private void BuildBrowsers()
        {
            browsers.AddToClassList("hitbox-browsers");

            VisualElement bar = new();
            bar.AddToClassList("hitbox-tabs");
            browsers.Add(bar);

            for (int i = 0; i < categories.Length; i++)
            {
                int index = i;
                Button button = new(() => SelectCategory(index)) { text = categories[i].Title };
                button.AddToClassList("hitbox-tabs__tab");
                bar.Add(button);
                categoryButtons.Add(button);

                VisualElement content = categories[i].Build(BuildSelectionActions, SEARCH_ROOT);
                content.AddToClassList("hitbox-category");
                browsers.Add(content);
                categoryContents.Add(content);
            }

            // Saved by title: a new type inserted in the alphabetical order doesn't shift the selected tab
            string savedTitle = SessionState.GetString(SELECTED_CATEGORY_SESSION_KEY, string.Empty);
            int savedIndex = Array.FindIndex(categories, category => category.Title == savedTitle);
            SelectCategory(Math.Max(savedIndex, 0));
        }

        private void SelectCategory(int index)
        {
            selectedCategory = index;
            SessionState.SetString(SELECTED_CATEGORY_SESSION_KEY, categories[index].Title);

            for (int i = 0; i < categories.Length; i++)
            {
                bool isSelected = i == index;
                categoryButtons[i].EnableInClassList("hitbox-tabs__tab--active", isSelected);
                categoryContents[i].style.display = isSelected ? DisplayStyle.Flex : DisplayStyle.None;
            }

            categories[index].Reload();
        }

        // ---------------------------------------------------------------- preview character

        // Above the inspector of the selected data: the character to preview it on, then "Edit".
        // Chosen per asset and saved as an editor preference: the runtime data knows nothing about it
        private void BuildSelectionActions(AnimationData data, VisualElement container)
        {
            List<AnimationProfile> profiles = FindProfiles();
            if (profiles.Count == 0)
            {
                container.Add(new Label("No AnimationProfile: create one to preview this animation."));
                return;
            }

            string prefsKey = PREVIEW_PROFILE_PREFS_KEY + GetGuid(data);
            string savedGuid = EditorPrefs.GetString(prefsKey, string.Empty);
            int savedIndex = profiles.FindIndex(profile => GetGuid(profile) == savedGuid);

            PopupField<AnimationProfile> previewField = new("Preview", profiles, Math.Max(savedIndex, 0),
                profile => profile.name, profile => profile.name);
            previewField.RegisterValueChangedCallback(evt => EditorPrefs.SetString(prefsKey, GetGuid(evt.newValue)));
            container.Add(previewField);

            Button editButton = new(() => AnimationConnectorStage.Open(data, previewField.value.Character)) { text = "Edit" };
            editButton.AddToClassList("attack-tool__edit-button");
            container.Add(editButton);
        }

        // Only the profiles that have a character to show
        private static List<AnimationProfile> FindProfiles()
        {
            List<AnimationProfile> profiles = new();
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(AnimationProfile)}"))
            {
                AnimationProfile profile = AssetDatabase.LoadAssetAtPath<AnimationProfile>(AssetDatabase.GUIDToAssetPath(guid));
                if (profile != null && profile.Character != null)
                    profiles.Add(profile);
            }

            return profiles;
        }

        private static string GetGuid(UnityEngine.Object asset)
            => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset));
    }
}
```

## `AnimationConnectorCategory.cs`

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using PFE.Core.ConnectAnimations;
using PFE.Editor.DatabaseBrowser;

namespace PFE.Editor.Tools.AnimationConnector
{
    // One sub-tab of the Animation Connector tab: the list of the assets of one AnimationData type, with an "Edit" button
    // and a "+ New" button that creates an asset of a concrete type deriving from it.
    // Non-generic base so the tool can keep every category in the same list.
    public abstract class AnimationConnectorCategory
    {
        protected const string ANIMATIONS_FOLDER = "Assets/_Project/Resources/Database/Animations";

        // Private field of GameDatabaseObject: nameof() is not usable from the editor assembly
        protected const string GUID_FIELD = "guidText";

        public string Title { get; }

        protected AnimationConnectorCategory(string title) => Title = title;

        public abstract VisualElement Build(Action<AnimationData, VisualElement> buildSelectionActions, string searchRoot);
        public abstract void Reload();

        // One category per type deriving directly from AnimationData (AttackData, ChargeData, DashData, PushbackData...),
        // sorted by title: a new branch of AnimationData gets its tab without touching the tool.
        // Deeper types (BasicAttackData : AttackData) are listed and created in the tab of their branch.
        public static AnimationConnectorCategory[] CreateForEveryType()
        {
            return TypeCache.GetTypesDerivedFrom<AnimationData>()
                .Where(type => type.BaseType == typeof(AnimationData) && !type.IsGenericTypeDefinition)
                .Select(type => (AnimationConnectorCategory)Activator.CreateInstance(typeof(AnimationConnectorCategory<>).MakeGenericType(type), GetTitle(type)))
                .OrderBy(category => category.Title, StringComparer.Ordinal)
                .ToArray();
        }

        // "AttackData" -> "Attack", "ChargeData" -> "Charge"
        private static string GetTitle(Type type)
        {
            const string SUFFIX = "Data";
            string name = type.Name.EndsWith(SUFFIX, StringComparison.Ordinal) && type.Name.Length > SUFFIX.Length
                ? type.Name[..^SUFFIX.Length]
                : type.Name;

            return ObjectNames.NicifyVariableName(name);
        }
    }

    public sealed class AnimationConnectorCategory<T> : AnimationConnectorCategory where T : AnimationData
    {
        private DatabaseBrowserView<T> browser;

        // Called through reflection by CreateForEveryType
        public AnimationConnectorCategory(string title) : base(title) { }

        public override VisualElement Build(Action<AnimationData, VisualElement> buildSelectionActions, string searchRoot)
        {
            // Action is contravariant: an Action<AnimationData, ...> is a valid Action<T, ...>
            browser = new DatabaseBrowserView<T>(Title, RequestCreate, buildSelectionActions, searchRoot);
            return browser.Build();
        }

        public override void Reload() => browser.Reload();

        // ---------------------------------------------------------------- creation

        private void RequestCreate()
        {
            List<Type> types = FindConcreteTypes();

            if (types.Count == 0)
            {
                Debug.LogWarning($"[AnimationConnectorTool] No concrete type derives from {typeof(T).Name}: create one first.");
                return;
            }

            if (types.Count == 1)
            {
                Create(types[0]);
                return;
            }

            // Several concrete types: let the user pick which one to create
            GenericMenu menu = new();
            foreach (Type type in types)
                menu.AddItem(new GUIContent(ObjectNames.NicifyVariableName(type.Name)), false, () => Create(type));

            menu.ShowAsContext();
        }

        private static List<Type> FindConcreteTypes()
        {
            IEnumerable<Type> types = TypeCache.GetTypesDerivedFrom<T>().Append(typeof(T));

            return types
                .Where(type => !type.IsAbstract && !type.IsGenericTypeDefinition)
                .OrderBy(type => type.Name, StringComparer.Ordinal)
                .ToList();
        }

        // Folder of the existing assets of this type (first one by path), or the Animations folder itself
        // for a type without any asset yet (the user picks or creates its sub-folder in the dialog)
        private static string GetCreateFolder()
        {
            string firstPath = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { ANIMATIONS_FOLDER })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .FirstOrDefault();

            return firstPath != null ? Path.GetDirectoryName(firstPath).Replace('\\', '/') : ANIMATIONS_FOLDER;
        }

        private void Create(Type type)
        {
            string defaultName = $"New {ObjectNames.NicifyVariableName(type.Name)}";
            string path = EditorUtility.SaveFilePanelInProject($"New {Title}", defaultName, "asset",
                $"Choose where to save the new {Title}.", GetCreateFolder());

            // Dialog cancelled
            if (string.IsNullOrEmpty(path))
                return;

            ScriptableObject asset = ScriptableObject.CreateInstance(type);
            AssetDatabase.CreateAsset(asset, path);

            // CreateInstance does not run OnValidate: assign the database id right away
            SerializedObject serialized = new(asset);
            serialized.FindProperty(GUID_FIELD).stringValue = Guid.NewGuid().ToString();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssets();

            browser.Reload();
            browser.SetSelection((T)asset);
            EditorGUIUtility.PingObject(asset);
        }
    }
}
```

## `AnimationConnectorTool.uss`

```css
.attack-tool {
    flex-direction: column;
    flex-grow: 1;
}

.attack-tool__edit-button {
    margin: 0;
    background-color: var(--pe-accent);
    color: var(--pe-text-strong);
    border-width: 0;
    border-radius: 4px;
    padding: 6px 12px;
    -unity-font-style: bold;
}

.attack-tool__edit-button:hover {
    opacity: 0.9;
}

/* ---------------------------------------------------------------- sub-tabs */

.hitbox-browsers,
.hitbox-category {
    flex-direction: column;
    flex-grow: 1;
    flex-shrink: 1;
    min-height: 0;
}

.hitbox-tabs {
    flex-direction: row;
    flex-shrink: 0;
    padding: 6px 12px 0 12px;
    border-bottom-width: 1px;
    border-bottom-color: var(--pe-card);
}

.hitbox-tabs__tab {
    margin: 0 4px 0 0;
    padding: 4px 12px;
    border-width: 0;
    border-radius: 4px 4px 0 0;
    background-color: transparent;
    color: var(--pe-text-soft);
}

.hitbox-tabs__tab:hover {
    color: var(--pe-text-strong);
}

.hitbox-tabs__tab--active {
    background-color: var(--pe-card);
    color: var(--pe-text-strong);
    -unity-font-style: bold;
}

/* ---------------------------------------------------------------- sections added under the inspector (PushbackDataEditor) */

.attack-edit__section {
    margin-top: 12px;
    padding-top: 8px;
    border-top-width: 1px;
    border-top-color: var(--pe-hairline);
}

.attack-edit__section-title {
    -unity-font-style: bold;
    color: var(--pe-text-strong);
    margin-bottom: 4px;
}
```
