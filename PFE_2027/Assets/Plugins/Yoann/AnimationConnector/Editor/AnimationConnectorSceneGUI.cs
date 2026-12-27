using System;
using UnityEditor;
using UnityEngine;

namespace AnimationConnector.Editor
{
    // Scene view of the AnimationConnectorStage: lets the editor of each flag, then the editors of the data, draw
    // themselves and their handles. It knows no kind of flag.
    internal static class AnimationConnectorSceneGUI
    {
        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
            SceneView.duringSceneGui += OnSceneGUI;

            ObjectChangeEvents.changesPublished -= OnChangesPublished;
            ObjectChangeEvents.changesPublished += OnChangesPublished;
        }

        private static void OnChangesPublished(ref ObjectChangeEventStream stream)
        {
            if (AnimationConnectorStage.Current != null)
                SceneView.RepaintAll();
        }

        private static void OnSceneGUI(SceneView sceneView)
        {
            AnimationConnectorStage stage = AnimationConnectorStage.Current;
            if (stage == null || !stage.IsValid || stage.Character == null)
                return;

            UpdateSelection(stage);

            IAnimationData data = stage.Data;
            ReadOnlySpan<IConnectorFlag> flags = data.Flags;
            for (int i = 0; i < flags.Length; i++)
            {
                IConnectorFlag flag = flags[i];
                if (flag != null)
                    FlagEditors.Get(flag.GetType()).DrawFlag(stage, flag, i);
            }

            foreach (AnimationDataEditor editor in AnimationDataEditors.GetAll(data))
                editor.DrawData(stage, data);
        }

        private static void UpdateSelection(AnimationConnectorStage stage)
        {
            // The selected flag was removed or replaced by one without handles
            if (stage.SelectedFlag >= 0 && !IsSelectable(stage.Data.Flags, stage.SelectedFlag))
                stage.SelectedFlag = -1;

            // Escape: stop editing the flag
            Event current = Event.current;
            if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape && stage.SelectedFlag >= 0)
            {
                stage.SelectedFlag = -1;
                current.Use();
            }

            // The handles of the selected flag replace Unity's
            UnityEditor.Tools.hidden = stage.SelectedFlag >= 0;
        }

        private static bool IsSelectable(ReadOnlySpan<IConnectorFlag> flags, int index)
            => index < flags.Length && flags[index] != null && FlagEditors.Get(flags[index].GetType()).IsSelectable;
    }
}
