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
