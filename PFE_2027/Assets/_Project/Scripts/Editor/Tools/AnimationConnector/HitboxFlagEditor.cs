using AnimationConnector.Editor;
using UnityEditor;
using UnityEngine;
using PFE.Core.ConnectAnimations;

namespace PFE.Editor.Tools.AnimationConnector
{
    // Draws every Hitbox flag on the bones of the previewed character: filled while its window is open.
    // Selected by its title in the timeline or its dot in the Scene view, then edited with HitboxHandles.
    public sealed class HitboxFlagEditor : FlagEditor<Hitbox>
    {
        private const float INACTIVE_ALPHA = 0.25f;
        private const float FILL_ALPHA = 0.5f;
        private const float DOT_SIZE = 0.06f;

        // One color per hitbox of the action, to tell them apart in the scene and in the timeline
        private static readonly Color[] PALETTE =
        {
            new(1f, 0.35f, 0.25f),
            new(0.3f, 0.8f, 1f),
            new(1f, 0.8f, 0.2f),
            new(0.6f, 1f, 0.4f),
            new(0.9f, 0.45f, 1f),
        };

        public override bool IsSelectable => true;

        public override Color GetColor(int index) => PALETTE[index % PALETTE.Length];

        protected override void OnSceneGUI(AnimationConnectorStage stage, Hitbox flag, int index)
        {
            if (!TryGetBone(stage, flag, index, out Transform bone))
                return;

            // Same geometry as the runtime
            HitboxMath.GetPose(bone, flag, out Vector3 center, out Quaternion rotation);
            Color color = GetColor(index);
            bool isSelected = index == stage.SelectedFlag;

            if (Event.current.type == EventType.Repaint)
            {
                bool isActive = isSelected || flag.Window.IsContains(stage.NormalizedTime);
                DrawShape(flag, center, rotation, color, isActive);
                Handles.Label(center, $"#{index}");
            }

            if (isSelected)
                HitboxHandles.Edit(stage, flag, index, bone);
            else
                DrawSelectionDot(stage, index, center, color);
        }

        private static bool TryGetBone(AnimationConnectorStage stage, Hitbox hitbox, int index, out Transform bone)
        {
            HitboxAnchors anchors = stage.Character.GetComponentInChildren<HitboxAnchors>();
            if (anchors != null && anchors.TryGet(hitbox.Anchor, out bone))
                return true;

            bone = null;
            if (Event.current.type != EventType.Repaint)
                return false;

            string problem = anchors == null
                ? "no HitboxAnchors component on this character"
                : $"missing anchor '{(hitbox.Anchor != null ? hitbox.Anchor.name : "?")}'";

            // Above the character, one line per hitbox
            Handles.Label(stage.Character.transform.position + Vector3.up * (2f + 0.2f * index), $"#{index}: {problem}");
            return false;
        }

        // Clickable dot at the center: on every event, it must receive the click
        private static void DrawSelectionDot(AnimationConnectorStage stage, int index, Vector3 center, Color color)
        {
            float size = HandleUtility.GetHandleSize(center) * DOT_SIZE;
            using (new Handles.DrawingScope(color))
            {
                if (Handles.Button(center, Quaternion.identity, size, size * 1.5f, Handles.DotHandleCap))
                    stage.SelectedFlag = index;
            }
        }

        private static void DrawShape(Hitbox hitbox, Vector3 center, Quaternion rotation, Color color, bool isActive)
        {
            Color wire = isActive ? color : WithAlpha(color, INACTIVE_ALPHA);
            Color fill = WithAlpha(color, FILL_ALPHA);

            switch (hitbox.Shape)
            {
                case HitboxShape.Box:
                    using (new Handles.DrawingScope(wire, Matrix4x4.TRS(center, rotation, Vector3.one)))
                        Handles.DrawWireCube(Vector3.zero, hitbox.Size);

                    if (isActive)
                    {
                        using (new Handles.DrawingScope(fill, Matrix4x4.TRS(center, rotation, hitbox.Size)))
                            Handles.CubeHandleCap(0, Vector3.zero, Quaternion.identity, 1f, EventType.Repaint);
                    }
                    break;

                case HitboxShape.Sphere:
                    float radius = hitbox.Size.x;
                    using (new Handles.DrawingScope(wire, Matrix4x4.TRS(center, rotation, Vector3.one)))
                    {
                        Handles.DrawWireDisc(Vector3.zero, Vector3.up, radius);
                        Handles.DrawWireDisc(Vector3.zero, Vector3.right, radius);
                        Handles.DrawWireDisc(Vector3.zero, Vector3.forward, radius);
                    }

                    if (isActive)
                    {
                        using (new Handles.DrawingScope(fill))
                            Handles.SphereHandleCap(0, center, rotation, radius * 2f, EventType.Repaint);   // size = diameter
                    }
                    break;

                case HitboxShape.Capsule:
                    DrawWireCapsule(center, rotation, hitbox.Size, wire);
                    break;
            }
        }

        private static void DrawWireCapsule(Vector3 center, Quaternion rotation, Vector3 size, Color color)
        {
            HitboxMath.GetCapsule(center, rotation, size, out Vector3 point0, out Vector3 point1, out float radius);
            float half = Vector3.Distance(point0, point1) * 0.5f;

            using (new Handles.DrawingScope(color, Matrix4x4.TRS(center, rotation, Vector3.one)))
            {
                Vector3 top = Vector3.up * half;
                Vector3 bottom = -top;

                Handles.DrawWireDisc(top, Vector3.up, radius);
                Handles.DrawWireDisc(bottom, Vector3.up, radius);

                Handles.DrawLine(top + Vector3.right * radius, bottom + Vector3.right * radius);
                Handles.DrawLine(top - Vector3.right * radius, bottom - Vector3.right * radius);
                Handles.DrawLine(top + Vector3.forward * radius, bottom + Vector3.forward * radius);
                Handles.DrawLine(top - Vector3.forward * radius, bottom - Vector3.forward * radius);

                Handles.DrawWireArc(top, Vector3.forward, Vector3.right, 180f, radius);
                Handles.DrawWireArc(top, Vector3.right, -Vector3.forward, 180f, radius);
                Handles.DrawWireArc(bottom, Vector3.forward, -Vector3.right, 180f, radius);
                Handles.DrawWireArc(bottom, Vector3.right, Vector3.forward, 180f, radius);
            }
        }

        private static Color WithAlpha(Color color, float alpha) => new(color.r, color.g, color.b, alpha);
    }
}
