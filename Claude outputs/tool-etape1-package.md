# Tool AnimationConnector — étape 1 : le package

Rien n'est encore écrit sur ton PC. Tous les fichiers sont nouveaux, dans `Assets/Plugins/Yoann/AnimationConnector/Editor/`. Aucun fichier existant n'est modifié.

Ordre de lecture conseillé : les extensions (ce que le jeu utilisera), la scène, les pistes, puis le panneau.

## `Extensions/FlagEditor.cs`

```csharp
using System;
using UnityEditor;
using UnityEngine;

namespace AnimationConnector.Editor
{
    // How the tool shows one type of flag. Projects derive from FlagEditor<TFlag>, never from this one
    public abstract class FlagEditor
    {
        public abstract Type FlagType { get; }

        // Clicking its title in the timeline selects it: OnSceneGUI then shows its handles (stage.SelectedFlag)
        public virtual bool IsSelectable => false;

        // index: position of the flag in IAnimationData.Flags
        public virtual string GetTitle(int index) => $"{ObjectNames.NicifyVariableName(FlagType.Name)} #{index}";

        public virtual Color GetColor(int index) => FlagEditors.GetDefaultColor(FlagType);

        internal virtual void DrawFlag(AnimationConnectorStage stage, IConnectorFlag flag, int index) { }

        internal virtual Vector3 GetFlagOffset(IConnectorFlag flag, float normalizedTime) => Vector3.zero;
    }

    // Derive from it to customize a flag: the tool finds the class by itself, nothing to register.
    // Optional: a flag without editor keeps its track, a title made from its type and an automatic color
    public abstract class FlagEditor<TFlag> : FlagEditor where TFlag : class, IConnectorFlag
    {
        public sealed override Type FlagType => typeof(TFlag);

        // Draws the flag in the preview scene. Called for every event of the Scene view, like Unity's OnSceneGUI
        protected virtual void OnSceneGUI(AnimationConnectorStage stage, TFlag flag, int index) { }

        // Where the flag has moved the character at this time of the clip (it starts at the origin, facing +Z)
        protected virtual Vector3 GetRootOffset(TFlag flag, float normalizedTime) => Vector3.zero;

        internal sealed override void DrawFlag(AnimationConnectorStage stage, IConnectorFlag flag, int index)
            => OnSceneGUI(stage, (TFlag)flag, index);

        internal sealed override Vector3 GetFlagOffset(IConnectorFlag flag, float normalizedTime)
            => GetRootOffset((TFlag)flag, normalizedTime);
    }
}
```

## `Extensions/FlagEditors.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AnimationConnector.Editor
{
    // The FlagEditor of each type of flag, found once per domain reload
    public static class FlagEditors
    {
        // Colors of the flags without one of their own, always the same for a given type
        private static readonly Color[] DEFAULT_COLORS =
        {
            new(0.75f, 0.55f, 0.35f),
            new(0.4f, 0.8f, 0.45f),
            new(0.95f, 0.85f, 0.3f),
            new(0.35f, 0.6f, 1f),
            new(0.95f, 0.65f, 0.2f),
            new(0.6f, 0.6f, 0.65f),
        };

        private static readonly Dictionary<Type, FlagEditor> editors = FindEditors();

        public static FlagEditor Get(Type flagType)
        {
            if (editors.TryGetValue(flagType, out FlagEditor editor))
                return editor;

            editor = new DefaultFlagEditor(flagType);
            editors.Add(flagType, editor);
            return editor;
        }

        public static Color GetDefaultColor(Type flagType)
        {
            // string.GetHashCode isn't guaranteed to be stable across sessions
            int hash = 0;
            foreach (char character in flagType.Name)
                hash = hash * 31 + character;

            return DEFAULT_COLORS[(hash & int.MaxValue) % DEFAULT_COLORS.Length];
        }

        private static Dictionary<Type, FlagEditor> FindEditors()
        {
            Dictionary<Type, FlagEditor> found = new();

            foreach (Type type in TypeCache.GetTypesDerivedFrom<FlagEditor>())
            {
                if (type.IsAbstract || type == typeof(DefaultFlagEditor))
                    continue;

                FlagEditor editor = (FlagEditor)Activator.CreateInstance(type);
                if (!found.TryAdd(editor.FlagType, editor))
                    Debug.LogError($"[AnimationConnector] '{type.Name}' and '{found[editor.FlagType].GetType().Name}' both edit '{editor.FlagType.Name}': only the second one is used.");
            }

            return found;
        }

        // Flag without an editor of its own
        private sealed class DefaultFlagEditor : FlagEditor
        {
            public override Type FlagType { get; }

            public DefaultFlagEditor(Type flagType) => FlagType = flagType;
        }
    }
}
```

## `Extensions/AnimationDataEditor.cs`

```csharp
using System;
using UnityEngine.UIElements;

namespace AnimationConnector.Editor
{
    // What the tool adds for one type of data. Projects derive from AnimationDataEditor<TData>, never from this one
    public abstract class AnimationDataEditor
    {
        public abstract Type DataType { get; }

        internal abstract void BuildSection(IAnimationData data, VisualElement section);
        internal abstract bool IsSectionOutdated(IAnimationData data);
        internal abstract void DrawData(AnimationConnectorStage stage, IAnimationData data);
    }

    // Derive from it when a type of data (and the types deriving from it) needs more than its inspector: the tool finds
    // the class by itself, nothing to register. One instance per type of data, shared by every asset
    public abstract class AnimationDataEditor<TData> : AnimationDataEditor where TData : class, IAnimationData
    {
        public sealed override Type DataType => typeof(TData);

        // Fills a section shown under the inspector of the data
        protected virtual void OnBuildSection(TData data, VisualElement section) { }

        // Checked on every change of the data: true builds the section again from scratch
        protected virtual bool NeedsRebuild(TData data) => false;

        // Draws in the preview scene. Called for every event of the Scene view, like Unity's OnSceneGUI
        protected virtual void OnSceneGUI(AnimationConnectorStage stage, TData data) { }

        internal sealed override void BuildSection(IAnimationData data, VisualElement section)
            => OnBuildSection((TData)data, section);

        internal sealed override bool IsSectionOutdated(IAnimationData data) => NeedsRebuild((TData)data);

        internal sealed override void DrawData(AnimationConnectorStage stage, IAnimationData data)
            => OnSceneGUI(stage, (TData)data);
    }
}
```

## `Extensions/AnimationDataEditors.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEditor;

namespace AnimationConnector.Editor
{
    // The AnimationDataEditors that apply to each type of data, found once per domain reload
    internal static class AnimationDataEditors
    {
        private static readonly List<AnimationDataEditor> editors = FindEditors();
        private static readonly Dictionary<Type, List<AnimationDataEditor>> editorsByDataType = new();

        public static List<AnimationDataEditor> GetAll(IAnimationData data)
        {
            Type dataType = data.GetType();
            if (editorsByDataType.TryGetValue(dataType, out List<AnimationDataEditor> matching))
                return matching;

            matching = editors.FindAll(editor => editor.DataType.IsAssignableFrom(dataType));
            editorsByDataType.Add(dataType, matching);
            return matching;
        }

        private static List<AnimationDataEditor> FindEditors()
        {
            List<AnimationDataEditor> found = new();

            foreach (Type type in TypeCache.GetTypesDerivedFrom<AnimationDataEditor>())
            {
                if (!type.IsAbstract)
                    found.Add((AnimationDataEditor)Activator.CreateInstance(type));
            }

            return found;
        }
    }
}
```

## `ConnectorProperties.cs`

```csharp
using System;
using UnityEditor;

namespace AnimationConnector.Editor
{
    // Serialized fields the tool reads on any flag, whatever the project.
    // nameof(): if a property is renamed, compilation breaks here instead of failing silently.
    public static class ConnectorProperties
    {
        // A flag with one of these as a [field: SerializeField] property gets its track in the timeline
        public static readonly string WINDOW = Backing(nameof(IConnectorFlag.Window));
        public static readonly string FRAME = Backing(nameof(IFrameFlag.Frame));

        public static readonly string START = Backing(nameof(TimeWindow.Start));
        public static readonly string END = Backing(nameof(TimeWindow.End));

        // "Assembly Namespace.Type": how Unity names the declared type of a [SerializeReference] field
        private static readonly string FLAG_TYPE_NAME = GetManagedTypeName(typeof(IConnectorFlag));

        // Hidden field generated by the compiler for a [field: SerializeField] property
        public static string Backing(string propertyName) => $"<{propertyName}>k__BackingField";

        // The [SerializeReference] list of IConnectorFlag of a data, found by its type: the project names it as it wants.
        // Same indices as IAnimationData.Flags. False while the list is empty.
        public static bool TryFindFlags(SerializedObject data, out SerializedProperty flags)
        {
            SerializedProperty iterator = data.GetIterator();
            bool enterChildren = true;

            while (iterator.Next(enterChildren))
            {
                enterChildren = false;
                if (!IsFlagList(iterator))
                    continue;

                flags = iterator.Copy();
                return true;
            }

            flags = null;
            return false;
        }

        private static bool IsFlagList(SerializedProperty property)
        {
            if (!property.isArray || property.propertyType != SerializedPropertyType.Generic || property.arraySize == 0)
                return false;

            SerializedProperty first = property.GetArrayElementAtIndex(0);
            return first.propertyType == SerializedPropertyType.ManagedReference
                   && first.managedReferenceFieldTypename == FLAG_TYPE_NAME;
        }

        private static string GetManagedTypeName(Type type) => $"{type.Assembly.GetName().Name} {type.FullName}";
    }
}
```

## `AnimationConnectorStage.cs`

```csharp
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AnimationConnector.Editor
{
    // Preview scene used to edit any IAnimationData on its animation, with a character of the project
    public sealed class AnimationConnectorStage : PreviewSceneStage
    {
        // Unity can't serialize an interface: the asset is kept, Data reads it as an IAnimationData
        [SerializeField] private ScriptableObject asset;
        [SerializeField] private GameObject characterPrefab;
        [SerializeField] private GameObject characterInstance;
        [SerializeField] private float currentSeconds;
        [SerializeField] private int selectedFlag = -1;

        // A single SerializedObject shared by the panel and the scene handles (recreated after a recompile)
        [NonSerialized] private SerializedObject serializedData;

        public static event Action<AnimationConnectorStage> OnOpened;
        public static event Action OnClosed;
        public static event Action<int> OnSelectionChanged;

        public static AnimationConnectorStage Current => StageUtility.GetCurrentStage() as AnimationConnectorStage;

        // Null once the asset is deleted
        public IAnimationData Data => asset != null ? (IAnimationData)asset : null;
        public ScriptableObject Asset => asset;
        public GameObject Character => characterInstance;
        public float CurrentSeconds => currentSeconds;
        public SerializedObject SerializedData => serializedData ??= new SerializedObject(asset);

        // Something can be shown: neither the asset nor its clip was removed since the stage opened
        public bool IsValid => Data != null && Data.AnimationClip != null;

        // Playhead on the clip [0, 1]
        public float NormalizedTime => IsValid ? currentSeconds / Data.AnimationClip.length : 0f;

        // Index in Flags of the flag edited with its scene handles (-1 = none)
        public int SelectedFlag
        {
            get => selectedFlag;
            set
            {
                if (selectedFlag == value)
                    return;

                selectedFlag = value;
                OnSelectionChanged?.Invoke(value);
                SceneView.RepaintAll();
            }
        }

        public static void Open(IAnimationData data, GameObject characterPrefab)
        {
            if (data is not ScriptableObject asset || asset == null)
            {
                Debug.LogWarning("[AnimationConnectorStage] Only an IAnimationData that is a ScriptableObject can be edited.");
                return;
            }

            if (data.AnimationClip == null)
            {
                Debug.LogWarning($"[AnimationConnectorStage] '{asset.name}' has no animation clip.", asset);
                return;
            }

            if (characterPrefab == null)
            {
                Debug.LogWarning($"[AnimationConnectorStage] No preview character given for '{asset.name}'.", asset);
                return;
            }

            AnimationConnectorStage stage = CreateInstance<AnimationConnectorStage>();
            stage.asset = asset;
            stage.characterPrefab = characterPrefab;
            StageUtility.GoToStage(stage, true);
        }

        protected override bool OnOpenStage()
        {
            if (!base.OnOpenStage())
                return false;

            characterInstance = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab, scene);
            characterInstance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            AnimationMode.StartAnimationMode();
            Sample(0f);
            OnOpened?.Invoke(this);
            return true;
        }

        protected override void OnCloseStage()
        {
            if (AnimationMode.InAnimationMode())
                AnimationMode.StopAnimationMode();

            OnClosed?.Invoke();

            // Global editor setting: give Unity its transform handles back
            UnityEditor.Tools.hidden = false;

            serializedData?.Dispose();
            serializedData = null;

            base.OnCloseStage();
        }

        protected override GUIContent CreateHeaderContent()
            => new(asset != null ? $"Animation: {asset.name}" : "Animation",
                EditorGUIUtility.IconContent("AnimationClip Icon").image);

        // Puts the character in the pose of the clip at this time
        public void Sample(float seconds)
        {
            if (!IsValid || characterInstance == null)
                return;

            if (!AnimationMode.InAnimationMode())
                AnimationMode.StartAnimationMode();

            AnimationClip clip = Data.AnimationClip;
            currentSeconds = Mathf.Clamp(seconds, 0f, clip.length);

            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(characterInstance, clip, currentSeconds);
            AnimationMode.EndSampling();

            // Like in game, some flags move the character (preview: it starts at the origin, facing +Z)
            characterInstance.transform.position = GetRootOffset(NormalizedTime);

            SceneView.RepaintAll();
        }

        // Where the flags have moved the character at a normalized time of the clip
        public Vector3 GetRootOffset(float normalizedTime)
        {
            Vector3 offset = Vector3.zero;

            ReadOnlySpan<IConnectorFlag> flags = Data.Flags;
            for (int i = 0; i < flags.Length; i++)
            {
                IConnectorFlag flag = flags[i];
                if (flag != null)
                    offset += FlagEditors.Get(flag.GetType()).GetFlagOffset(flag, normalizedTime);
            }

            return offset;
        }
    }
}
```

## `AnimationConnectorSceneGUI.cs`

```csharp
using System;
using UnityEditor;
using UnityEngine;

namespace AnimationConnector.Editor
{
    // Scene view of the AnimationConnectorStage: lets the editor of each flag, then the editors of the data, draw
    // themselves and their handles. It knows no kind of flag.
    internal static class AnimationConnectorSceneGUI
    {
        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            SceneView.duringSceneGui += OnSceneGUI;

            ObjectChangeEvents.changesPublished -= OnChangesPublished;
            ObjectChangeEvents.changesPublished += OnChangesPublished;
        }

        private static void OnChangesPublished(ref ObjectChangeEventStream stream)
        {
            if (AnimationConnectorStage.Current != null)
                SceneView.RepaintAll();
        }

        private static void OnSceneGUI(SceneView sceneView)
        {
            AnimationConnectorStage stage = AnimationConnectorStage.Current;
            if (stage == null || !stage.IsValid || stage.Character == null)
                return;

            UpdateSelection(stage);

            IAnimationData data = stage.Data;
            ReadOnlySpan<IConnectorFlag> flags = data.Flags;
            for (int i = 0; i < flags.Length; i++)
            {
                IConnectorFlag flag = flags[i];
                if (flag != null)
                    FlagEditors.Get(flag.GetType()).DrawFlag(stage, flag, i);
            }

            foreach (AnimationDataEditor editor in AnimationDataEditors.GetAll(data))
                editor.DrawData(stage, data);
        }

        private static void UpdateSelection(AnimationConnectorStage stage)
        {
            // The selected flag was removed or replaced by one without handles
            if (stage.SelectedFlag >= 0 && !IsSelectable(stage.Data.Flags, stage.SelectedFlag))
                stage.SelectedFlag = -1;

            // Escape: stop editing the flag
            Event current = Event.current;
            if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape && stage.SelectedFlag >= 0)
            {
                stage.SelectedFlag = -1;
                current.Use();
            }

            // The handles of the selected flag replace Unity's
            UnityEditor.Tools.hidden = stage.SelectedFlag >= 0;
        }

        private static bool IsSelectable(ReadOnlySpan<IConnectorFlag> flags, int index)
            => index < flags.Length && flags[index] != null && FlagEditors.Get(flags[index].GetType()).IsSelectable;
    }
}
```

## `Tracks/TimelineTrack.cs`

```csharp
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AnimationConnector.Editor
{
    // One line of the timeline, edited by dragging: the playhead, the snapping to the clip frames and the Undo are here,
    // what is drawn and dragged is in the derived tracks
    public abstract class TimelineTrack : VisualElement
    {
        protected readonly int totalFrames;

        private readonly SerializedObject serializedObject;
        private readonly VisualElement playhead;

        private bool isDragging;
        private int undoGroup;

        protected TimelineTrack(SerializedObject serializedObject, int totalFrames)
        {
            this.serializedObject = serializedObject;
            this.totalFrames = Mathf.Max(1, totalFrames);

            AddToClassList("connector-track");

            playhead = new VisualElement { pickingMode = PickingMode.Ignore };
            playhead.AddToClassList("connector-track__playhead");
            Add(playhead);

            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
        }

        // Puts the elements back where the serialized values say
        public abstract void Refresh();

        // True if this element can be dragged, time being where it was grabbed
        protected abstract bool TryBeginDrag(IEventHandler target, float time);

        // Writes the new values with SetTime (applied by the base class)
        protected abstract void Drag(float time);

        public void SetPlayhead(float normalizedTime)
            => playhead.style.left = Length.Percent(Mathf.Clamp01(normalizedTime) * 100f);

        // The playhead stays above everything else
        protected void AddContent(VisualElement element) => Insert(IndexOf(playhead), element);

        protected float Snap(float time) => Mathf.Round(time * totalFrames) / totalFrames;

        // Writes only a real change: no Undo entry while the pointer stays on the same frame
        protected static void SetTime(SerializedProperty property, float time)
        {
            if (!Mathf.Approximately(property.floatValue, time))
                property.floatValue = time;
        }

        private float ToTime(float localX) => layout.width > 0f ? Mathf.Clamp01(localX / layout.width) : 0f;

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0)
                return;

            serializedObject.Update();

            // Clicks on the content bubble up to the track: evt.target tells what was clicked
            if (!TryBeginDrag(evt.target, ToTime(evt.localPosition.x)))
                return;

            isDragging = true;
            undoGroup = Undo.GetCurrentGroup();
            this.CapturePointer(evt.pointerId);
            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (!isDragging || !this.HasPointerCapture(evt.pointerId))
                return;

            serializedObject.Update();
            Drag(ToTime(evt.localPosition.x));

            // Still on the same snapped frame: nothing was written
            if (!serializedObject.ApplyModifiedProperties())
                return;

            Refresh();
            SceneView.RepaintAll();
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (!this.HasPointerCapture(evt.pointerId))
                return;

            this.ReleasePointer(evt.pointerId);
            isDragging = false;
            Undo.CollapseUndoOperations(undoGroup); // the whole drag = a single Ctrl+Z
        }
    }
}
```

## `Tracks/TimeWindowTrack.cs`

```csharp
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AnimationConnector.Editor
{
    // The bar of a flag with a Window. Dragging the bar moves it, dragging one of its edges stretches or shortens it
    public sealed class TimeWindowTrack : TimelineTrack
    {
        private readonly SerializedProperty start;
        private readonly SerializedProperty end;
        private readonly VisualElement bar;
        private readonly VisualElement startGrip;
        private readonly VisualElement endGrip;

        private IEventHandler dragged;
        private float grabOffset;

        public TimeWindowTrack(SerializedProperty window, Color color, int totalFrames)
            : base(window.serializedObject, totalFrames)
        {
            start = window.FindPropertyRelative(ConnectorProperties.START);
            end = window.FindPropertyRelative(ConnectorProperties.END);

            bar = new VisualElement();
            bar.AddToClassList("connector-track__bar");
            bar.style.backgroundColor = color;
            AddContent(bar);

            // Children of the bar: they follow both of its ends
            startGrip = AddGrip("connector-track__grip--start");
            endGrip = AddGrip("connector-track__grip--end");

            Refresh();
        }

        public override void Refresh()
        {
            bar.style.left = Length.Percent(start.floatValue * 100f);
            bar.style.width = Length.Percent(Mathf.Max(0f, end.floatValue - start.floatValue) * 100f);
        }

        protected override bool TryBeginDrag(IEventHandler target, float time)
        {
            if (target != bar && target != startGrip && target != endGrip)
                return false;

            dragged = target;
            grabOffset = time - start.floatValue;
            return true;
        }

        protected override void Drag(float time)
        {
            if (dragged == startGrip)
            {
                SetTime(start, Mathf.Min(Snap(time), end.floatValue));
                return;
            }

            if (dragged == endGrip)
            {
                SetTime(end, Mathf.Max(Snap(time), start.floatValue));
                return;
            }

            float length = end.floatValue - start.floatValue;
            float newStart = Mathf.Clamp(Snap(time - grabOffset), 0f, 1f - length);
            SetTime(start, newStart);
            SetTime(end, newStart + length);
        }

        private VisualElement AddGrip(string sideClass)
        {
            VisualElement grip = new() { tooltip = "Drag to resize" };
            grip.AddToClassList("connector-track__grip");
            grip.AddToClassList(sideClass);
            bar.Add(grip);
            return grip;
        }
    }
}
```

## `Tracks/FrameTrack.cs`

```csharp
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AnimationConnector.Editor
{
    // The marker of a flag that happens on a single Frame (IFrameFlag), dragged frame by frame.
    // Frame is a normalized time [0, 1]: one tick per clip frame shows where the marker can land
    public sealed class FrameTrack : TimelineTrack
    {
        // Past this many frames the ticks get too close to read: they are not drawn
        private const int MAX_FRAME_TICKS = 120;

        private readonly SerializedProperty frame;
        private readonly VisualElement marker;

        public FrameTrack(SerializedProperty frame, Color color, int totalFrames)
            : base(frame.serializedObject, totalFrames)
        {
            this.frame = frame;
            AddFrameTicks();

            marker = new VisualElement();
            marker.AddToClassList("connector-track__marker");
            marker.style.backgroundColor = color;
            AddContent(marker);

            Refresh();
        }

        public override void Refresh()
        {
            float time = Mathf.Clamp01(frame.floatValue);
            marker.style.left = Length.Percent(time * 100f);
            marker.tooltip = $"Frame {Mathf.RoundToInt(time * totalFrames)} / {totalFrames}   ·   t = {time:0.00}";
        }

        // Only the marker can be grabbed: a click elsewhere on the track changes nothing
        protected override bool TryBeginDrag(IEventHandler target, float time) => target == marker;

        protected override void Drag(float time) => SetTime(frame, Snap(time));

        private void AddFrameTicks()
        {
            if (totalFrames > MAX_FRAME_TICKS)
                return;

            for (int i = 1; i < totalFrames; i++)
            {
                VisualElement tick = new() { pickingMode = PickingMode.Ignore };
                tick.AddToClassList("connector-track__frame-tick");
                tick.style.left = Length.Percent(i * 100f / totalFrames);
                AddContent(tick);
            }
        }
    }
}
```

## `AnimationConnectorPanel.cs`

```csharp
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace AnimationConnector.Editor
{
    // Edits the data opened in the AnimationConnectorStage: the timeline of its flags, the playback, then its inspector.
    // To be placed in any window or tab: it follows the stage by itself and stays empty while none is open.
    public sealed class AnimationConnectorPanel : VisualElement
    {
        private const string STYLE_NAME = "AnimationConnectorPanel";

        // True when a data starts being edited, false when the stage closes: the host shows its own content instead
        public event Action<bool> OnEditingChanged;

        public bool IsEditing { get; private set; }

        private SerializedObject serializedData;

        // Timeline
        private VisualElement trackContainer;
        private readonly List<TimelineTrack> tracks = new();
        // Row of each selectable flag, by its index in Flags
        private readonly Dictionary<int, VisualElement> selectableRows = new();
        // Type of every flag when the tracks were built: a change rebuilds them
        private readonly List<string> trackedFlagTypes = new();
        private int totalFrames;

        // Sections added by the AnimationDataEditors of the project
        private readonly Dictionary<AnimationDataEditor, VisualElement> sections = new();

        // Playback
        private SliderInt frameSlider;
        private Label timeLabel;
        private Button playButton;
        private bool isPlaying;
        private double lastTickTime;

        public AnimationConnectorPanel()
        {
            AddToClassList("connector-panel");
            LoadStyle();

            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                AnimationConnectorStage.OnOpened += OnStageOpened;
                AnimationConnectorStage.OnClosed += OnStageClosed;
                AnimationConnectorStage.OnSelectionChanged += OnSelectionChanged;
                Refresh();
            });

            RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                AnimationConnectorStage.OnOpened -= OnStageOpened;
                AnimationConnectorStage.OnClosed -= OnStageClosed;
                AnimationConnectorStage.OnSelectionChanged -= OnSelectionChanged;
                StopPlayback();
            });
        }

        // Shows what the current stage edits. Called by itself when a stage opens or closes
        public void Refresh()
        {
            ClearContent();

            AnimationConnectorStage stage = AnimationConnectorStage.Current;
            bool isEditing = stage != null && stage.IsValid;
            if (isEditing)
                BuildContent(stage);

            if (IsEditing == isEditing)
                return;

            IsEditing = isEditing;
            OnEditingChanged?.Invoke(isEditing);
        }

        // Found by name: the package can be moved to another folder
        private void LoadStyle()
        {
            foreach (string guid in AssetDatabase.FindAssets($"{STYLE_NAME} t:{nameof(StyleSheet)}"))
                styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(AssetDatabase.GUIDToAssetPath(guid)));
        }

        // ---------------------------------------------------------------- stage

        private void OnStageOpened(AnimationConnectorStage stage) => Refresh();

        // The SerializedObject of the stage is about to be released: the panel lets go of it right away, then looks at
        // where the editor returns to on the next frame
        private void OnStageClosed()
        {
            ClearContent();
            schedule.Execute(Refresh);
        }

        private void OnSelectionChanged(int selected)
        {
            foreach (KeyValuePair<int, VisualElement> row in selectableRows)
                row.Value.EnableInClassList("connector-row--selected", row.Key == selected);
        }

        // ---------------------------------------------------------------- content

        private void ClearContent()
        {
            StopPlayback();
            Clear();
            tracks.Clear();
            selectableRows.Clear();
            trackedFlagTypes.Clear();
            sections.Clear();
            serializedData = null;
            trackContainer = null;
            frameSlider = null;
            timeLabel = null;
            playButton = null;
        }

        private void BuildContent(AnimationConnectorStage stage)
        {
            serializedData = stage.SerializedData;
            serializedData.Update();

            // Fresh container on every rebuild: its change tracking goes away with it
            ScrollView content = new(ScrollViewMode.Vertical);
            content.AddToClassList("connector-panel__content");
            Add(content);

            content.Add(BuildHeader(stage));
            content.Add(BuildTimeline(stage));

            // The regular inspector of the data (Odin's if the project has it): the type pickers of the flags come with it
            content.Add(new InspectorElement(stage.Asset));
            BuildSections(stage.Data, content);

            // Called on every change of the asset, wherever it comes from (inspector, handles, tracks, Undo...)
            content.TrackSerializedObjectValue(serializedData, OnDataChanged);
        }

        private static VisualElement BuildHeader(AnimationConnectorStage stage)
        {
            VisualElement header = new();
            header.AddToClassList("connector-header");

            Label title = new($"Editing: {stage.Asset.name}");
            title.AddToClassList("connector-header__title");
            header.Add(title);

            VisualElement buttons = new();
            buttons.AddToClassList("connector-header__buttons");
            buttons.Add(new Button(() => stage.SelectedFlag = -1)
            {
                text = "Deselect",
                tooltip = "Stop editing the selected flag (Esc in the Scene view)."
            });
            buttons.Add(new Button(StageUtility.GoToMainStage) { text = "Back to Scene" });
            header.Add(buttons);

            return header;
        }

        private void BuildSections(IAnimationData data, VisualElement content)
        {
            foreach (AnimationDataEditor editor in AnimationDataEditors.GetAll(data))
            {
                VisualElement section = new();
                editor.BuildSection(data, section);
                content.Add(section);
                sections.Add(editor, section);
            }
        }

        private void OnDataChanged(SerializedObject _)
        {
            AnimationConnectorStage stage = AnimationConnectorStage.Current;
            if (stage == null || serializedData == null)
                return;

            // The clip was removed: nothing left to edit
            if (!stage.IsValid)
            {
                Refresh();
                return;
            }

            // Flags added, removed or replaced: new rows. Otherwise the tracks only follow their values
            if (HasTrackLayoutChanged())
                BuildTracks(stage);
            else
            {
                foreach (TimelineTrack track in tracks)
                    track.Refresh();
            }

            foreach (KeyValuePair<AnimationDataEditor, VisualElement> section in sections)
            {
                if (!section.Key.IsSectionOutdated(stage.Data))
                    continue;

                section.Value.Clear();
                section.Key.BuildSection(stage.Data, section.Value);
            }

            // The flags may move the character differently: put it back where the playhead says
            stage.Sample(stage.CurrentSeconds);
        }

        // ---------------------------------------------------------------- timeline

        private VisualElement BuildTimeline(AnimationConnectorStage stage)
        {
            totalFrames = GetTotalFrames(stage);

            VisualElement timeline = new();
            timeline.AddToClassList("connector-timeline");

            trackContainer = new VisualElement();
            timeline.Add(trackContainer);
            BuildTracks(stage);

            // Same row as a track: the slider lines up with the bars above it
            frameSlider = new SliderInt(0, totalFrames);
            frameSlider.AddToClassList("connector-timeline__slider");
            frameSlider.SetValueWithoutNotify(GetFrame(stage));
            frameSlider.RegisterValueChangedCallback(evt =>
            {
                StopPlayback();
                GoToFrame(evt.newValue);
            });
            timeline.Add(CreateRow("Frame", frameSlider));

            VisualElement controls = new();
            controls.AddToClassList("connector-timeline__controls");
            controls.Add(new Button(() => StepFrame(-1)) { text = "◀" });
            playButton = new Button(TogglePlayback) { text = "Play" };
            controls.Add(playButton);
            controls.Add(new Button(() => StepFrame(+1)) { text = "▶" });

            timeLabel = new Label();
            timeLabel.AddToClassList("connector-timeline__label");
            controls.Add(timeLabel);
            timeline.Add(controls);

            UpdatePlayhead(stage);
            return timeline;
        }

        private void BuildTracks(AnimationConnectorStage stage)
        {
            trackContainer.Clear();
            tracks.Clear();
            selectableRows.Clear();
            trackedFlagTypes.Clear();

            if (!ConnectorProperties.TryFindFlags(serializedData, out SerializedProperty flags))
                return;

            for (int i = 0; i < flags.arraySize; i++)
            {
                SerializedProperty flag = flags.GetArrayElementAtIndex(i);
                trackedFlagTypes.Add(flag.managedReferenceFullTypename);

                // Empty slot: no type picked yet
                if (flag.managedReferenceValue == null)
                    continue;

                FlagEditor editor = FlagEditors.Get(flag.managedReferenceValue.GetType());
                if (!TryCreateTrack(flag, editor.GetColor(i), out TimelineTrack track))
                    continue;

                track.SetPlayhead(stage.NormalizedTime);
                tracks.Add(track);

                VisualElement row = CreateRow(editor.GetTitle(i), track);
                trackContainer.Add(row);

                if (editor.IsSelectable)
                    MakeSelectable(row, i);
            }

            OnSelectionChanged(stage.SelectedFlag);
        }

        // From what the flag serializes: a Frame gives a marker, a Window a bar, nothing no track (whole action)
        private bool TryCreateTrack(SerializedProperty flag, Color color, out TimelineTrack track)
        {
            SerializedProperty frame = flag.FindPropertyRelative(ConnectorProperties.FRAME);
            if (frame != null)
            {
                track = new FrameTrack(frame, color, totalFrames);
                return true;
            }

            SerializedProperty window = flag.FindPropertyRelative(ConnectorProperties.WINDOW);
            if (window != null)
            {
                track = new TimeWindowTrack(window, color, totalFrames);
                return true;
            }

            track = null;
            return false;
        }

        private void MakeSelectable(VisualElement row, int index)
        {
            Label label = row.Q<Label>(className: "connector-row__label");
            label.AddToClassList("connector-row__label--selectable");
            label.RegisterCallback<ClickEvent>(_ =>
            {
                if (AnimationConnectorStage.Current != null)
                    AnimationConnectorStage.Current.SelectedFlag = index;
            });
            selectableRows.Add(index, row);
        }

        // Fixed-width title + stretching area: every row lines up
        private static VisualElement CreateRow(string title, VisualElement area)
        {
            VisualElement row = new();
            row.AddToClassList("connector-row");

            Label label = new(title) { tooltip = title };
            label.AddToClassList("connector-row__label");
            row.Add(label);
            row.Add(area);
            return row;
        }

        private bool HasTrackLayoutChanged()
        {
            if (!ConnectorProperties.TryFindFlags(serializedData, out SerializedProperty flags))
                return trackedFlagTypes.Count > 0;

            if (flags.arraySize != trackedFlagTypes.Count)
                return true;

            for (int i = 0; i < flags.arraySize; i++)
            {
                if (flags.GetArrayElementAtIndex(i).managedReferenceFullTypename != trackedFlagTypes[i])
                    return true;
            }

            return false;
        }

        // ---------------------------------------------------------------- playhead

        private static int GetTotalFrames(AnimationConnectorStage stage)
            => Mathf.Max(1, Mathf.RoundToInt(stage.Data.AnimationClip.length * stage.Data.AnimationClip.frameRate));

        private static int GetFrame(AnimationConnectorStage stage)
            => Mathf.RoundToInt(stage.CurrentSeconds * stage.Data.AnimationClip.frameRate);

        private void StepFrame(int direction)
        {
            StopPlayback();
            GoToFrame(Mathf.Clamp(frameSlider.value + direction, 0, totalFrames));
        }

        private void GoToFrame(int frame)
        {
            AnimationConnectorStage stage = AnimationConnectorStage.Current;
            if (stage == null || !stage.IsValid)
                return;

            stage.Sample(frame / stage.Data.AnimationClip.frameRate);
            UpdatePlayhead(stage);
        }

        private void UpdatePlayhead(AnimationConnectorStage stage)
        {
            int frame = GetFrame(stage);
            frameSlider.SetValueWithoutNotify(frame);
            timeLabel.text = $"{frame} / {totalFrames}   ·   t = {stage.NormalizedTime:0.00}   ·   {stage.CurrentSeconds:0.00}s";

            foreach (TimelineTrack track in tracks)
                track.SetPlayhead(stage.NormalizedTime);
        }

        // ---------------------------------------------------------------- playback

        private void TogglePlayback()
        {
            if (isPlaying)
                StopPlayback();
            else
                StartPlayback();
        }

        private void StartPlayback()
        {
            isPlaying = true;
            lastTickTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += PlaybackTick;
            playButton.text = "Pause";
        }

        // Also called by the host when its tab is hidden
        public void StopPlayback()
        {
            if (!isPlaying)
                return;

            isPlaying = false;
            EditorApplication.update -= PlaybackTick;
            playButton.text = "Play";
        }

        private void PlaybackTick()
        {
            AnimationConnectorStage stage = AnimationConnectorStage.Current;
            if (stage == null || !stage.IsValid)
            {
                StopPlayback();
                return;
            }

            double now = EditorApplication.timeSinceStartup;
            float delta = (float)(now - lastTickTime);
            lastTickTime = now;

            // The preview always loops
            stage.Sample(Mathf.Repeat(stage.CurrentSeconds + delta, stage.Data.AnimationClip.length));
            UpdatePlayhead(stage);
        }
    }
}
```

## `AnimationConnectorPanel.uss`

```css
/* Default colors: a host can override these variables with a more specific selector */
.connector-panel {
    --connector-canvas: #1D1D1F;
    --connector-card: #303035;
    --connector-hairline: #3A3A3E;
    --connector-accent: #5B9DFF;
    --connector-text-strong: #F2F2F3;
    --connector-text-soft: #C7C7CC;
    --connector-text-muted: #8A8A90;
}

.connector-panel,
.connector-panel__content {
    flex-direction: column;
    flex-grow: 1;
}

/* ---------------------------------------------------------------- header */

.connector-header {
    flex-direction: row;
    align-items: center;
    justify-content: space-between;
    padding: 10px 12px;
    margin-bottom: 8px;
    background-color: var(--connector-card);
    border-radius: 6px;
}

.connector-header__title {
    -unity-font-style: bold;
    font-size: 14px;
    color: var(--connector-text-strong);
    flex-shrink: 1;
}

.connector-header__buttons {
    flex-direction: row;
}

/* ---------------------------------------------------------------- timeline */

.connector-timeline {
    padding: 8px 12px;
    margin-bottom: 8px;
    background-color: var(--connector-card);
    border-radius: 6px;
}

.connector-timeline__slider {
    flex-grow: 1;
    margin-left: 0;
    margin-right: 0;
}

.connector-timeline__controls {
    flex-direction: row;
    align-items: center;
    margin-top: 4px;
}

.connector-timeline__label {
    margin-left: 12px;
    color: var(--connector-text-muted);
    -unity-font-style: italic;
}

/* One row = fixed-width title + stretching area: tracks and slider are aligned */
.connector-row {
    flex-direction: row;
    align-items: center;
    height: 20px;
    margin-bottom: 3px;
}

.connector-row__label {
    width: 110px;
    min-width: 110px;
    -unity-text-align: middle-left;
    color: var(--connector-text-soft);
    overflow: hidden;
}

.connector-row__label--selectable:hover {
    color: var(--connector-text-strong);
}

.connector-row--selected > .connector-row__label {
    color: var(--connector-accent);
    -unity-font-style: bold;
}

.connector-row--selected > .connector-track {
    border-color: var(--connector-accent);
}

/* ---------------------------------------------------------------- tracks */

.connector-track {
    flex-grow: 1;
    height: 16px;
    position: relative;
    background-color: var(--connector-canvas);
    border-width: 1px;
    border-color: var(--connector-hairline);
    border-radius: 3px;
    overflow: hidden;
}

.connector-track__playhead {
    position: absolute;
    top: 0;
    bottom: 0;
    width: 1px;
    background-color: var(--connector-text-strong);
}

.connector-track__bar {
    position: absolute;
    top: 0;
    bottom: 0;
    min-width: 12px; /* a very short window stays grabbable by both handles */
    border-radius: 2px;
    opacity: 0.85;
    cursor: move-arrow;
}

.connector-track__bar:hover {
    opacity: 1;
}

/* Edge handles: small light bars at both ends, resize cursor */
.connector-track__grip {
    position: absolute;
    top: 1px;
    bottom: 1px;
    width: 5px;
    border-radius: 2px;
    background-color: rgba(255, 255, 255, 0.55);
    cursor: resize-horizontal;
}

.connector-track__grip:hover {
    background-color: rgba(255, 255, 255, 0.95);
}

.connector-track__grip--start {
    left: 0;
}

.connector-track__grip--end {
    right: 0;
}

/* A flag on a single frame: a vertical marker, centered on it */
.connector-track__marker {
    position: absolute;
    top: 0;
    bottom: 0;
    width: 4px;
    margin-left: -2px;
    border-radius: 1px;
    cursor: resize-horizontal;
}

.connector-track__marker:hover {
    width: 6px;
    margin-left: -3px;
}

/* One small tick per clip frame on a frame track: where the marker can land */
.connector-track__frame-tick {
    position: absolute;
    top: 9px;
    bottom: 0;
    width: 1px;
    background-color: var(--connector-hairline);
}
```

## `AnimationConnector.Editor.asmdef`

```json
{
    "name": "AnimationConnector.Editor",
    "rootNamespace": "AnimationConnector.Editor",
    "references": [
        "GUID:df6a77476b695b94db4f72479bc5bf39"
    ],
    "includePlatforms": [
        "Editor"
    ],
    "excludePlatforms": [],
    "allowUnsafeCode": false,
    "overrideReferences": false,
    "precompiledReferences": [],
    "autoReferenced": true,
    "defineConstraints": [],
    "versionDefines": [],
    "noEngineReferences": false
}
```
