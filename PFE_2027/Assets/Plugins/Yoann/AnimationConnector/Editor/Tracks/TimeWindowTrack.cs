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
