using AnimationConnector.Editor;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using PFE.Core.ConnectAnimations;

namespace PFE.Editor.Tools.AnimationConnector
{
    // Edit handles of the selected hitbox, following Unity's active tool (W / E / R),
    // and the Local/Global setting of the toolbar.
    public static class HitboxHandles
    {
        private static readonly string OFFSET = ConnectorProperties.Backing(nameof(Hitbox.Offset));
        private static readonly string ROTATION = ConnectorProperties.Backing(nameof(Hitbox.Rotation));
        private static readonly string SIZE = ConnectorProperties.Backing(nameof(Hitbox.Size));

        // Reused: they keep their internal state (grabbed face) during the drag
        private static readonly BoxBoundsHandle boxHandle = new();
        private static readonly SphereBoundsHandle sphereHandle = new();
        private static readonly CapsuleBoundsHandle capsuleHandle = new() { heightAxis = CapsuleBoundsHandle.HeightAxis.Y };

        // index: position of the hitbox in the flags of the data
        public static void Edit(AnimationConnectorStage stage, Hitbox hitbox, int index, Transform bone)
        {
            SerializedObject data = stage.SerializedData;
            data.Update();

            if (!ConnectorProperties.TryFindFlags(data, out SerializedProperty flags))
                return;

            SerializedProperty flag = flags.GetArrayElementAtIndex(index);

            // Same geometry as the runtime
            HitboxMath.GetPose(bone, hitbox, out Vector3 center, out Quaternion rotation);

            switch (UnityEditor.Tools.current)
            {
                case Tool.Move:
                    Move(flag, bone, center, rotation);
                    break;

                case Tool.Rotate:
                    Rotate(flag, bone, center, rotation);
                    break;

                case Tool.Scale:
                case Tool.Rect:
                    Resize(flag, hitbox, bone, center, rotation);
                    break;
            }

            data.ApplyModifiedProperties();
        }

        private static void Move(SerializedProperty flag, Transform bone, Vector3 center, Quaternion rotation)
        {
            bool isLocal = UnityEditor.Tools.pivotRotation == PivotRotation.Local;

            EditorGUI.BeginChangeCheck();
            Vector3 newCenter = Handles.PositionHandle(center, isLocal ? rotation : Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
                SetCenter(flag, bone, newCenter);
        }

        private static void Rotate(SerializedProperty flag, Transform bone, Vector3 center, Quaternion rotation)
        {
            EditorGUI.BeginChangeCheck();
            Quaternion newRotation = Handles.RotationHandle(rotation, center);
            if (EditorGUI.EndChangeCheck())
                flag.FindPropertyRelative(ROTATION).vector3Value = (Quaternion.Inverse(bone.rotation) * newRotation).eulerAngles;
        }

        private static void Resize(SerializedProperty flag, Hitbox hitbox, Transform bone, Vector3 center, Quaternion rotation)
        {
            Vector3 size = hitbox.Size;
            Vector3 centerShift = Vector3.zero;     // In the space of the hitbox: a dragged face moves its center

            EditorGUI.BeginChangeCheck();
            using (new Handles.DrawingScope(Matrix4x4.TRS(center, rotation, Vector3.one)))
            {
                switch (hitbox.Shape)
                {
                    case HitboxShape.Box:
                        boxHandle.center = Vector3.zero;
                        boxHandle.size = size;
                        boxHandle.DrawHandle();
                        size = boxHandle.size;
                        centerShift = boxHandle.center;
                        break;

                    case HitboxShape.Sphere:
                        sphereHandle.center = Vector3.zero;
                        sphereHandle.radius = size.x;
                        sphereHandle.DrawHandle();
                        size.x = sphereHandle.radius;
                        centerShift = sphereHandle.center;
                        break;

                    case HitboxShape.Capsule:
                        capsuleHandle.center = Vector3.zero;
                        capsuleHandle.radius = size.x;
                        capsuleHandle.height = size.y;
                        capsuleHandle.DrawHandle();
                        size.x = capsuleHandle.radius;
                        size.y = capsuleHandle.height;
                        centerShift = capsuleHandle.center;
                        break;
                }
            }

            if (!EditorGUI.EndChangeCheck())
                return;

            flag.FindPropertyRelative(SIZE).vector3Value = size;
            SetCenter(flag, bone, center + rotation * centerShift);
        }

        // The hitbox stores its center as an offset from its bone
        private static void SetCenter(SerializedProperty flag, Transform bone, Vector3 center)
            => flag.FindPropertyRelative(OFFSET).vector3Value = Quaternion.Inverse(bone.rotation) * (center - bone.position);
    }
}
