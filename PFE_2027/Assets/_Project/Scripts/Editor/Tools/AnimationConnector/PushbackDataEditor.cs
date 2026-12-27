using AnimationConnector.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using PFE.Core.Fight;
using PFE.Core.Fight.Pushbacks;

namespace PFE.Editor.Tools.AnimationConnector
{
    // Adds the knockback redirect cone to the edition of a PushbackData: its inspector under the fields of the pushback,
    // its shape and handles in the Scene view.
    // Preview: the character is hit from the front, so the knockback (and the cone) points behind it.
    public sealed class PushbackDataEditor : AnimationDataEditor<PushbackData>
    {
        private const float MAX_HALF_ANGLE = 90f;
        private const float GROUND_OFFSET = 0.02f;
        private const float HANDLE_SIZE = 0.08f;

        private static readonly string RANGE = ConnectorProperties.Backing(nameof(KnockbackRedirectData.Range));
        private static readonly string HALF_ANGLE = ConnectorProperties.Backing(nameof(KnockbackRedirectData.HalfAngle));

        private static readonly Color WIRE_COLOR = new(1f, 0.6f, 0.15f);
        private static readonly Color FILL_COLOR = new(1f, 0.6f, 0.15f, 0.12f);

        // Cone shown in the section: another one assigned to the pushback rebuilds it
        private KnockbackRedirectData shownRedirect;

        // SerializedObject of the edited cone, recreated when another one is shown
        private SerializedObject serializedRedirect;

        // ---------------------------------------------------------------- section

        protected override bool NeedsRebuild(PushbackData data) => data.Redirect != shownRedirect;

        protected override void OnBuildSection(PushbackData data, VisualElement section)
        {
            shownRedirect = data.Redirect;
            section.AddToClassList("attack-edit__section");

            Label title = new("Knockback Redirect");
            title.AddToClassList("attack-edit__section-title");
            section.Add(title);

            if (shownRedirect == null)
            {
                section.Add(new HelpBox(
                    "No cone assigned: the knockback goes straight. Assign a Knockback Redirect asset in the Redirect field above to edit it here and in the Scene view.",
                    HelpBoxMessageType.Info));
                return;
            }

            section.Add(new HelpBox(
                $"Shared asset '{shownRedirect.name}': changes apply to every pushback using it.", HelpBoxMessageType.None));
            section.Add(new InspectorElement(shownRedirect));
        }

        // ---------------------------------------------------------------- scene

        protected override void OnSceneGUI(AnimationConnectorStage stage, PushbackData data)
        {
            // Optional: a pushback without cone goes straight
            if (data.Redirect == null)
                return;

            if (serializedRedirect == null || serializedRedirect.targetObject != data.Redirect)
            {
                serializedRedirect?.Dispose();
                serializedRedirect = new SerializedObject(data.Redirect);
            }

            serializedRedirect.Update();
            SerializedProperty range = serializedRedirect.FindProperty(RANGE);
            SerializedProperty halfAngle = serializedRedirect.FindProperty(HALF_ANGLE);

            // The animation can tilt the character: the cone stays flat on the ground
            Transform root = stage.Character.transform;
            Vector3 origin = root.position + Vector3.up * GROUND_OFFSET;
            Vector3 axis = Vector3.ProjectOnPlane(-root.forward, Vector3.up).normalized;

            if (Event.current.type == EventType.Repaint)
                DrawCone(origin, axis, range.floatValue, halfAngle.floatValue);

            using (new Handles.DrawingScope(WIRE_COLOR))
            {
                EditRange(range, origin, axis);
                EditHalfAngle(halfAngle, origin, axis, range.floatValue);
            }

            serializedRedirect.ApplyModifiedProperties();
        }

        // Dot at the tip of the cone, sliding along its axis
        private static void EditRange(SerializedProperty range, Vector3 origin, Vector3 axis)
        {
            Vector3 tip = origin + axis * range.floatValue;

            EditorGUI.BeginChangeCheck();
            Vector3 newTip = Handles.Slider(tip, axis, GetHandleSize(tip), Handles.DotHandleCap, 0f);
            if (EditorGUI.EndChangeCheck())
                range.floatValue = Mathf.Max(0f, Vector3.Dot(newTip - origin, axis));
        }

        // Dot on the right edge of the cone: its angle to the axis, on the ground
        private static void EditHalfAngle(SerializedProperty halfAngle, Vector3 origin, Vector3 axis, float range)
        {
            Vector3 edge = origin + GetEdge(axis, halfAngle.floatValue) * range;

            EditorGUI.BeginChangeCheck();
            Vector3 newEdge = Handles.FreeMoveHandle(edge, GetHandleSize(edge), Vector3.zero, Handles.DotHandleCap);
            if (EditorGUI.EndChangeCheck())
            {
                Vector3 direction = Vector3.ProjectOnPlane(newEdge - origin, Vector3.up);
                halfAngle.floatValue = Mathf.Clamp(Vector3.Angle(axis, direction), 0f, MAX_HALF_ANGLE);
            }
        }

        private static void DrawCone(Vector3 origin, Vector3 axis, float range, float halfAngle)
        {
            Vector3 left = GetEdge(axis, -halfAngle);
            Vector3 right = GetEdge(axis, halfAngle);

            using (new Handles.DrawingScope(FILL_COLOR))
                Handles.DrawSolidArc(origin, Vector3.up, left, halfAngle * 2f, range);

            using (new Handles.DrawingScope(WIRE_COLOR))
            {
                Handles.DrawWireArc(origin, Vector3.up, left, halfAngle * 2f, range);
                Handles.DrawLine(origin, origin + left * range);
                Handles.DrawLine(origin, origin + right * range);
                Handles.DrawDottedLine(origin, origin + axis * range, 4f);
            }

            Handles.Label(origin + axis * (range + 0.3f),
                $"Knockback redirect  {range:0.0} m · {halfAngle * 2f:0}°\n(preview: hit from the front)");
        }

        private static Vector3 GetEdge(Vector3 axis, float angle) => Quaternion.AngleAxis(angle, Vector3.up) * axis;

        private static float GetHandleSize(Vector3 position) => HandleUtility.GetHandleSize(position) * HANDLE_SIZE;
    }
}
