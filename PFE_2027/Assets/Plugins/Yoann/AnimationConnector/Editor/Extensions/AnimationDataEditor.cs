using System;
using UnityEngine.UIElements;

namespace AnimationConnector.Editor
{
    // What the tool adds for one type of data. Projects derive from AnimationDataEditor<TData>, never from this one
    public abstract class AnimationDataEditor
    {
        public abstract Type DataType { get; }

        internal abstract void BuildSection(IAnimationData data, VisualElement section);
        internal abstract bool IsSectionOutdated(IAnimationData data);
        internal abstract void DrawData(AnimationConnectorStage stage, IAnimationData data);
    }

    // Derive from it when a type of data (and the types deriving from it) needs more than its inspector: the tool finds
    // the class by itself, nothing to register. One instance per type of data, shared by every asset
    public abstract class AnimationDataEditor<TData> : AnimationDataEditor where TData : class, IAnimationData
    {
        public sealed override Type DataType => typeof(TData);

        // Fills a section shown under the inspector of the data
        protected virtual void OnBuildSection(TData data, VisualElement section) { }

        // Checked on every change of the data: true builds the section again from scratch
        protected virtual bool NeedsRebuild(TData data) => false;

        // Draws in the preview scene. Called for every event of the Scene view, like Unity's OnSceneGUI
        protected virtual void OnSceneGUI(AnimationConnectorStage stage, TData data) { }

        internal sealed override void BuildSection(IAnimationData data, VisualElement section)
            => OnBuildSection((TData)data, section);

        internal sealed override bool IsSectionOutdated(IAnimationData data) => NeedsRebuild((TData)data);

        internal sealed override void DrawData(AnimationConnectorStage stage, IAnimationData data)
            => OnSceneGUI(stage, (TData)data);
    }
}
