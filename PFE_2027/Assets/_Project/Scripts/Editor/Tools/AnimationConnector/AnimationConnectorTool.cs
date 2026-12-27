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
