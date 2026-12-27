# Tool AnimationConnector — étape 2 : le jeu

Rien n'est encore écrit sur ton PC. Les scripts vont dans `Assets/_Project/Scripts/Editor/Tools/AnimationConnector/`, et l'asmdef est dans `Assets/_Project/Scripts/Editor/`.

| Fichier | Action |
|---|---|
| `HitboxFlagEditor.cs` | nouveau, remplace `HitboxDrawer.cs` |
| `HitboxHandles.cs` | réécrit, sort du `#if false` |
| `DisplacementFlagEditor.cs` | nouveau, remplace `DisplacementPreview.cs` |
| `PushbackDataEditor.cs` | nouveau, remplace `KnockbackRedirectHandles.cs` |
| `PFE.Editor.asmdef` | deux références ajoutées à la fin : `AnimationConnector` et `AnimationConnector.Editor` |
| `HitboxDrawer.cs`, `DisplacementPreview.cs`, `KnockbackRedirectHandles.cs` | supprimés, avec leur `.meta` |

## `HitboxFlagEditor.cs`

```csharp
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
```

## `HitboxHandles.cs`

```csharp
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
```

## `DisplacementFlagEditor.cs`

```csharp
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
```

## `PushbackDataEditor.cs`

```csharp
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
```

## `PFE.Editor.asmdef`

```json
{
    "name": "PFE.Editor",
    "rootNamespace": "PFE.Editor",
    "references": [
        "GUID:73dc112201320564299160a8a979c10f",
        "GUID:3c0fcd646ee1ed44ca0ebce7f0e6b47b",
        "GUID:21d1eb854b91ade49bc69a263d12bee2",
        "GUID:d8b63aba1907145bea998dd612889d6b",
        "GUID:111d4e39aeddad44898002abada9c174",
        "GUID:3aec8f720e94af547ac266c12aac8446",
        "GUID:df6a77476b695b94db4f72479bc5bf39",
        "GUID:f69b0dd3f19729042a5d4ec8224fc008"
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
