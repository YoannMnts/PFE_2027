using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace PFE.Editor.Tools.AnimationConnector
{
    // A timeline track for an IFrameFlag (SfxLauncher...): a single marker on its launch frame.
    // LaunchFrame is a normalized time (0-1): the marker is snapped to the clip frames, with one tick per frame.
    // Dragging the marker moves it frame by frame.
    public sealed class FrameEventTrack : VisualElement
    {
        // Past this many frames the ticks get too close to read: they are not drawn
        private const int MAX_FRAME_TICKS = 120;

        private readonly SerializedProperty launchFrame;
        private readonly int totalFrames;
        private readonly VisualElement marker;
        private readonly VisualElement playhead;

        private bool isDragging;
        private int undoGroup;

        public FrameEventTrack(SerializedProperty frameEvent, Color color, int totalFrames)
        {
            launchFrame = frameEvent.FindPropertyRelative(AnimationConnectorPropertyPaths.LaunchFrame);
            this.totalFrames = Mathf.Max(1, totalFrames);

            AddToClassList("attack-track");
            AddFrameTicks();

            marker = new VisualElement();
            marker.AddToClassList("attack-track__marker");
            marker.style.backgroundColor = color;
            Add(marker);

            playhead = new VisualElement();
            playhead.AddToClassList("attack-track__playhead");
            playhead.pickingMode = PickingMode.Ignore;
            Add(playhead);

            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);

            Refresh();
        }

        private void AddFrameTicks()
        {
            if (totalFrames > MAX_FRAME_TICKS)
                return;

            for (int frame = 1; frame < totalFrames; frame++)
            {
                VisualElement tick = new();
                tick.AddToClassList("attack-track__frame-tick");
                tick.pickingMode = PickingMode.Ignore;
                tick.style.left = Length.Percent(frame * 100f / totalFrames);
                Add(tick);
            }
        }

        public void Refresh()
        {
            float time = Mathf.Clamp01(launchFrame.floatValue);
            marker.style.left = Length.Percent(time * 100f);
            marker.tooltip = $"Frame {ToFrame(time)} / {totalFrames}   ·   t = {time:0.00}";
        }

        public void SetPlayhead(float normalizedTime)
            => playhead.style.left = Length.Percent(Mathf.Clamp01(normalizedTime) * 100f);

        private int ToFrame(float time) => Mathf.RoundToInt(time * totalFrames);

        private float ToTime(float localX) => layout.width > 0f ? Mathf.Clamp01(localX / layout.width) : 0f;

        private float Snap(float time) => Mathf.Round(time * totalFrames) / totalFrames;

        private void OnPointerDown(PointerDownEvent evt)
        {
            // Only the marker is grabbable: a click elsewhere on the track changes nothing
            if (evt.button != 0 || evt.target != marker)
                return;

            launchFrame.serializedObject.Update();
            isDragging = true;
            undoGroup = Undo.GetCurrentGroup();
            this.CapturePointer(evt.pointerId);
            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (!isDragging || !this.HasPointerCapture(evt.pointerId))
                return;

            launchFrame.serializedObject.Update();
            float time = Snap(ToTime(evt.localPosition.x));

            // Still on the same snapped frame: nothing to write (no Undo entry per pixel)
            if (Mathf.Approximately(time, launchFrame.floatValue))
                return;

            launchFrame.floatValue = time;
            launchFrame.serializedObject.ApplyModifiedProperties();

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
