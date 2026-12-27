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
