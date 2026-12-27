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
