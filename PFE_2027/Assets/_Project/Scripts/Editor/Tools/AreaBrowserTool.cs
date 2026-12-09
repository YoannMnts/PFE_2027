using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using PFE.Core.Area;
using PFE.Editor.DatabaseBrowser;

namespace PFE.Editor.Tools
{
    /// <summary>
    /// Area tab: list of AreaData (like the Enemy tab) + "Edit Prefab" button on the selected area.
    /// When an area prefab is open (through the button or any other way), the tab switches to edit mode
    /// and shows the data inspector: SpawnAnchors are placed in the SceneView and enemies are assigned here.
    /// </summary>
    public sealed class AreaBrowserTool : IEditorTool
    {
        private const string BrowserStylePath = "Assets/_Project/Scripts/Editor/DatabaseBrowser/DatabaseBrowser.uss";
        private const string AreaStylePath = "Assets/_Project/Scripts/Editor/Tools/AreaBrowserTool.uss";
        private const string SearchRoot = "Assets/_Project/Resources/Database";
        private const string AREA_DATA_ROOT = SearchRoot + "/Area";
        private const string AREA_PREFAB_ROOT = "Assets/_Project/Prefabs/Area";
        private const string AREA_TEMPLATE_PATH = AREA_PREFAB_ROOT + "/AreaTemplate.prefab";

        // Serialized names of the fields filled at creation (AreaPrefab is an auto-property with a private setter)
        private const string GUID_PROPERTY = "guidText";
        private const string AREA_PREFAB_PROPERTY = "<AreaPrefab>k__BackingField";

        // Kinds offered by the creation panel: the label is also the data sub folder
        private static readonly (string label, Type type)[] AREA_KINDS =
        {
            ("Road", typeof(RoadAreaData)),
            ("Campfire", typeof(CampfireAreaData)),
            ("Dialogue", typeof(DialogueAreaData)),
        };

        public string DisplayName => "Area";
        public string Icon => "▦";
        public int Order => 20;

        private readonly VisualElement root = new();
        private readonly List<AreaData> editableAreas = new();

        private DatabaseBrowserView<AreaData> browser;
        private VisualElement browserContent;
        private VisualElement editPanel;
        private UnityEditor.Editor cachedEditor;

        // Area picked through "Edit Prefab": takes priority when several datas share the same prefab.
        private AreaData requestedArea;
        private AreaData editedArea;

        private VisualElement createPanel;
        private TextField createNameField;
        private DropdownField createKindField;
        private Label createPreview;
        private Label createError;

        public VisualElement BuildUI()
        {
            root.AddToClassList("area-tool");
            StyleSheetLoader.Load(root, BrowserStylePath);
            StyleSheetLoader.Load(root, AreaStylePath);

            root.Add(BuildCreatePanel());

            browser = new DatabaseBrowserView<AreaData>(DisplayName, ShowCreatePanel, BuildSelectionActions);
            browserContent = browser.Build();
            root.Add(browserContent);

            editPanel = new VisualElement();
            editPanel.AddToClassList("area-edit");
            root.Add(editPanel);

            // Prefab stages are only listened to while the tab is displayed (the content is detached
            // when switching tab and when closing the window). OnActivated resyncs on return.
            root.RegisterCallback<AttachToPanelEvent>(_ => Subscribe());
            root.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                Unsubscribe();
                AreaSpawnGizmos.Hide();
            });

            ShowBrowser();
            return root;
        }

        public void OnActivated()
        {
            browser?.Reload();
            RefreshMode(PrefabStageUtility.GetCurrentPrefabStage());
        }

        public void OnDeactivated() { }

        private void Subscribe()
        {
            Unsubscribe();
            PrefabStage.prefabStageOpened += OnPrefabStageOpened;
            PrefabStage.prefabStageClosing += OnPrefabStageClosing;
        }

        private void Unsubscribe()
        {
            PrefabStage.prefabStageOpened -= OnPrefabStageOpened;
            PrefabStage.prefabStageClosing -= OnPrefabStageClosing;
        }

        private void OnPrefabStageOpened(PrefabStage stage) => RefreshMode(stage);

        // During "closing", the stage is still the current stage: wait for the next frame to know
        // where we return to (main scene, or parent prefab when editing a nested prefab).
        private void OnPrefabStageClosing(PrefabStage stage)
            => root.schedule.Execute(() => RefreshMode(PrefabStageUtility.GetCurrentPrefabStage()));

        private void BuildSelectionActions(AreaData area, VisualElement container)
        {
            Button editButton = new(() => OpenPrefab(area)) { text = "Edit Prefab" };
            editButton.AddToClassList("area-tool__edit-button");
            container.Add(editButton);
        }

        private void OpenPrefab(AreaData area)
        {
            if (area.AreaPrefab == null)
            {
                Debug.LogWarning($"[AreaBrowserTool] '{area.name}' has no Prefab assigned.", area);
                return;
            }

            requestedArea = area;
            string path = AssetDatabase.GetAssetPath(area.AreaPrefab);

            PrefabStage current = PrefabStageUtility.GetCurrentPrefabStage();
            if (current != null && current.assetPath == path)
            {
                RefreshMode(current);
                return;
            }

            PrefabStageUtility.OpenPrefab(path);
        }

        private void RefreshMode(PrefabStage stage)
        {
            editableAreas.Clear();
            if (stage != null)
                CollectAreasUsingPrefab(stage.assetPath, editableAreas);

            if (editableAreas.Count == 0)
            {
                AreaData lastEdited = editedArea;
                editedArea = null;
                requestedArea = null;
                ShowBrowser();

                if (lastEdited != null)
                    browser.SetSelection(lastEdited);
                return;
            }

            if (requestedArea != null && editableAreas.Contains(requestedArea))
                editedArea = requestedArea;
            else if (editedArea == null || !editableAreas.Contains(editedArea))
                editedArea = editableAreas[0];

            ShowEditPanel();
        }

        private static void CollectAreasUsingPrefab(string prefabPath, List<AreaData> results)
        {
            string[] guids = AssetDatabase.FindAssets($"t:{nameof(AreaData)}", new[] { SearchRoot });
            foreach (string guid in guids)
            {
                AreaData area = AssetDatabase.LoadAssetAtPath<AreaData>(AssetDatabase.GUIDToAssetPath(guid));
                if (area != null && area.AreaPrefab != null && AssetDatabase.GetAssetPath(area.AreaPrefab) == prefabPath)
                    results.Add(area);
            }

            results.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        private void ShowBrowser()
        {
            AreaSpawnGizmos.Hide();
            browserContent.style.display = DisplayStyle.Flex;
            editPanel.style.display = DisplayStyle.None;
        }

        private void ShowEditPanel()
        {
            HideCreatePanel();
            editPanel.Clear();

            VisualElement header = new();
            header.AddToClassList("area-edit__header");

            VisualElement titles = new();
            titles.AddToClassList("area-edit__titles");

            Label title = new($"Editing: {editedArea.name}");
            title.AddToClassList("area-edit__title");
            Label subtitle = new($"Prefab: {editedArea.AreaPrefab.name}");
            subtitle.AddToClassList("area-edit__subtitle");

            titles.Add(title);
            titles.Add(subtitle);
            header.Add(titles);

            Button backButton = new(() => StageUtility.GoToMainStage()) { text = "Back to Scene" };
            backButton.AddToClassList("area-edit__button");
            header.Add(backButton);

            editPanel.Add(header);

            if (editableAreas.Count > 1)
            {
                List<string> choices = editableAreas.ConvertAll(a => a.name);
                DropdownField dropdown = new("Area Data", choices, editableAreas.IndexOf(editedArea));
                dropdown.AddToClassList("area-edit__dropdown");
                dropdown.RegisterValueChangedCallback(_ =>
                {
                    if (dropdown.index < 0)
                        return;

                    editedArea = editableAreas[dropdown.index];
                    requestedArea = editedArea;
                    // Rebuilds the panel after the callback, not during it.
                    editPanel.schedule.Execute(ShowEditPanel);
                });
                editPanel.Add(dropdown);
            }

            ScrollView inspectorScroll = new(ScrollViewMode.Vertical);
            inspectorScroll.AddToClassList("area-edit__inspector");

            UnityEditor.Editor.CreateCachedEditor(editedArea, null, ref cachedEditor);
            inspectorScroll.Add(new InspectorElement(cachedEditor));
            editPanel.Add(inspectorScroll);

            browserContent.style.display = DisplayStyle.None;
            editPanel.style.display = DisplayStyle.Flex;

            AreaSpawnGizmos.Show(editedArea);
        }

        // ---- creation -------------------------------------------------------

        private VisualElement BuildCreatePanel()
        {
            createPanel = new VisualElement();
            createPanel.AddToClassList("area-create");
            createPanel.style.display = DisplayStyle.None;

            Label title = new("New Area");
            title.AddToClassList("area-create__title");
            createPanel.Add(title);

            createNameField = new TextField("Name");
            createNameField.RegisterValueChangedCallback(_ => RefreshPreview());
            createPanel.Add(createNameField);

            List<string> kinds = new(AREA_KINDS.Length);
            foreach ((string label, Type _) in AREA_KINDS)
                kinds.Add(label);

            createKindField = new DropdownField("Type", kinds, 0);
            createKindField.RegisterValueChangedCallback(_ => RefreshPreview());
            createPanel.Add(createKindField);

            createPreview = new Label();
            createPreview.AddToClassList("area-create__preview");
            createPanel.Add(createPreview);

            createError = new Label();
            createError.AddToClassList("area-create__error");
            createPanel.Add(createError);

            VisualElement buttons = new();
            buttons.AddToClassList("area-create__buttons");

            Button cancel = new(HideCreatePanel) { text = "Cancel" };
            cancel.AddToClassList("area-create__secondary-button");
            Button create = new(CreateArea) { text = "Create" };
            create.AddToClassList("area-create__primary-button");

            buttons.Add(cancel);
            buttons.Add(create);
            createPanel.Add(buttons);

            return createPanel;
        }

        private void ShowCreatePanel()
        {
            createNameField.SetValueWithoutNotify(string.Empty);
            createError.text = string.Empty;
            RefreshPreview();

            createPanel.style.display = DisplayStyle.Flex;
            createNameField.Focus();
        }

        private void HideCreatePanel() => createPanel.style.display = DisplayStyle.None;

        private (string label, Type type) SelectedKind => AREA_KINDS[Mathf.Max(createKindField.index, 0)];

        // Paths shared by the preview and the creation, so they can't diverge
        private static string GetDataFolder((string label, Type type) kind, string areaName) => $"{AREA_DATA_ROOT}/{kind.label}/{areaName}";
        private static string GetDataPath((string label, Type type) kind, string areaName) => $"{GetDataFolder(kind, areaName)}/{areaName}Data.asset";
        private static string GetPrefabFolder(string areaName) => $"{AREA_PREFAB_ROOT}/{areaName}";
        private static string GetPrefabPath(string areaName) => $"{GetPrefabFolder(areaName)}/{areaName}.prefab";

        // Lists the files that will be created, so the user knows where to find them
        private void RefreshPreview()
        {
            string areaName = string.IsNullOrWhiteSpace(createNameField.value) ? "<Name>" : createNameField.value.Trim();
            createPreview.text = $"{GetDataPath(SelectedKind, areaName)}\n{GetPrefabPath(areaName)}";
        }

        private void CreateArea()
        {
            string areaName = createNameField.value?.Trim();
            if (string.IsNullOrEmpty(areaName) || areaName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                createError.text = "Enter a valid name.";
                return;
            }

            (string label, Type type) kind = SelectedKind;
            string dataFolder = GetDataFolder(kind, areaName);
            string prefabFolder = GetPrefabFolder(areaName);

            if (AssetDatabase.IsValidFolder(dataFolder) || AssetDatabase.IsValidFolder(prefabFolder))
            {
                createError.text = $"An area named '{areaName}' already exists.";
                return;
            }

            GameObject template = AssetDatabase.LoadAssetAtPath<GameObject>(AREA_TEMPLATE_PATH);
            if (template == null)
            {
                createError.text = $"Area template not found at '{AREA_TEMPLATE_PATH}'.";
                return;
            }

            EnsureFolder(dataFolder);
            EnsureFolder(prefabFolder);

            GameObject variant = CreatePrefabVariant(template, GetPrefabPath(areaName));
            if (variant == null)
            {
                createError.text = "Failed to create the prefab variant.";
                return;
            }

            AreaData data = (AreaData)ScriptableObject.CreateInstance(kind.type);
            AssetDatabase.CreateAsset(data, GetDataPath(kind, areaName));

            SerializedObject serialized = new(data);
            serialized.FindProperty(GUID_PROPERTY).stringValue = Guid.NewGuid().ToString();
            serialized.FindProperty(AREA_PREFAB_PROPERTY).objectReferenceValue = variant.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            HideCreatePanel();
            browser.Reload();
            browser.SetSelection(data);
        }

        // Instantiated in a preview scene so the open scene is neither modified nor dirtied.
        // Saving an instance of a prefab as a new asset creates a variant of it.
        private static GameObject CreatePrefabVariant(GameObject template, string path)
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(template, previewScene);
                instance.name = Path.GetFileNameWithoutExtension(path);
                return PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        // AssetDatabase.CreateFolder only creates one level
        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            int slash = folder.LastIndexOf('/');
            string parent = folder.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }
    }
}
