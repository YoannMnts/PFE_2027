using AnimationConnector;
using AnimationConnector.Editor;
using UnityEditor;
using UnityEngine;
using PFE.Core.ConnectAnimations;
using PFE.Core.Curves;

namespace PFE.Editor.Tools.AnimationConnector
{
    // Slides the previewed character along its Displacement flags, and draws their path on the ground with one tick per
    // physics step (close ticks = slow, spread ticks = fast) and a dot at the playhead.
    // Preview direction: the initial forward of the character (in game: where it faces when the window opens).
    public sealed class DisplacementFlagEditor : FlagEditor<Displacement>
    {
        private const float TICK_HALF_WIDTH = 0.08f;
        private const float DOT_SIZE = 0.06f;
        private const float LABEL_OFFSET = 0.3f;
        private const int MAX_TICKS = 300;

        private static readonly Color COLOR = new(0.85f, 0.45f, 0.75f);
        private static readonly Vector3 GROUND_OFFSET = Vector3.up * 0.02f;     // Just above the ground: always visible

        public override Color GetColor(int index) => COLOR;

        protected override Vector3 GetRootOffset(Displacement flag, float normalizedTime)
            => Vector3.forward * GetDistance(flag, normalizedTime);

        protected override void OnSceneGUI(AnimationConnectorStage stage, Displacement flag, int index)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            TimeWindow window = flag.Window;
            float seconds = (window.End - window.Start) * stage.Data.PlaySeconds;
            float distance = GetDistance(flag, window.End);
            if (seconds <= 0f || distance <= 0f)
                return;

            // The previous displacements already moved the character: this one starts where they end
            Vector3 start = stage.GetRootOffset(window.Start) + GROUND_OFFSET;
            Vector3 end = start + Vector3.forward * distance;

            using (new Handles.DrawingScope(GetColor(index)))
            {
                Handles.DrawLine(start, end);
                int steps = DrawSteps(flag, start, seconds);
                Handles.Label(end + Vector3.forward * LABEL_OFFSET, $"{GetTitle(index)}  {distance:0.0} m · {seconds:0.00} s · {steps} steps");

                Vector3 current = stage.GetRootOffset(stage.NormalizedTime) + GROUND_OFFSET;
                Handles.DrawSolidDisc(current, Vector3.up, HandleUtility.GetHandleSize(current) * DOT_SIZE);
            }
        }

        // One tick per physics step, as the runtime moves the character. Returns the number of steps
        private static int DrawSteps(Displacement displacement, Vector3 start, float seconds)
        {
            TimeWindow window = displacement.Window;
            Vector3 side = Vector3.right * TICK_HALF_WIDTH;
            int steps = Mathf.Min(Mathf.CeilToInt(seconds / Time.fixedDeltaTime), MAX_TICKS);

            for (int i = 0; i <= steps; i++)
            {
                float progress = Mathf.Min(i * Time.fixedDeltaTime / seconds, 1f);
                Vector3 point = start + Vector3.forward * GetDistance(displacement, Mathf.Lerp(window.Start, window.End, progress));
                Handles.DrawLine(point - side, point + side);
            }

            return steps;
        }

        // Meters travelled at a normalized time of the clip (same math as the runtime)
        private static float GetDistance(Displacement displacement, float normalizedTime)
        {
            TimeWindow window = displacement.Window;
            float curveDuration = displacement.ProgressOverWindow.GetProgressDuration();
            float length = window.End - window.Start;
            if (curveDuration <= 0f || length <= 0f || normalizedTime <= window.Start)
                return 0f;

            float progress = Mathf.Min((normalizedTime - window.Start) / length, 1f);
            return displacement.ProgressOverWindow.EvaluateProgressDelta(0f, progress * curveDuration) * displacement.Distance;
        }
    }
}
