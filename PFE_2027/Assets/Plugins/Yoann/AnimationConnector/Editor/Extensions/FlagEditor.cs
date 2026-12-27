using System;
using UnityEditor;
using UnityEngine;

namespace AnimationConnector.Editor
{
    // How the tool shows one type of flag. Projects derive from FlagEditor<TFlag>, never from this one
    public abstract class FlagEditor
    {
        public abstract Type FlagType { get; }

        // Clicking its title in the timeline selects it: OnSceneGUI then shows its handles (stage.SelectedFlag)
        public virtual bool IsSelectable => false;

        // index: position of the flag in IAnimationData.Flags
        public virtual string GetTitle(int index) => $"{ObjectNames.NicifyVariableName(FlagType.Name)} #{index}";

        public virtual Color GetColor(int index) => FlagEditors.GetDefaultColor(FlagType);

        internal virtual void DrawFlag(AnimationConnectorStage stage, IConnectorFlag flag, int index) { }

        internal virtual Vector3 GetFlagOffset(IConnectorFlag flag, float normalizedTime) => Vector3.zero;
    }

    // Derive from it to customize a flag: the tool finds the class by itself, nothing to register.
    // Optional: a flag without editor keeps its track, a title made from its type and an automatic color
    public abstract class FlagEditor<TFlag> : FlagEditor where TFlag : class, IConnectorFlag
    {
        public sealed override Type FlagType => typeof(TFlag);

        // Draws the flag in the preview scene. Called for every event of the Scene view, like Unity's OnSceneGUI
        protected virtual void OnSceneGUI(AnimationConnectorStage stage, TFlag flag, int index) { }

        // Where the flag has moved the character at this time of the clip (it starts at the origin, facing +Z)
        protected virtual Vector3 GetRootOffset(TFlag flag, float normalizedTime) => Vector3.zero;

        internal sealed override void DrawFlag(AnimationConnectorStage stage, IConnectorFlag flag, int index)
            => OnSceneGUI(stage, (TFlag)flag, index);

        internal sealed override Vector3 GetFlagOffset(IConnectorFlag flag, float normalizedTime)
            => GetRootOffset((TFlag)flag, normalizedTime);
    }
}
