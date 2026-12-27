using System;
using UnityEngine;

namespace AnimationConnector
{
    // What the runner plays. Implemented by the project's own data, whatever its base class (ScriptableObject,
    // database object...): the package never needs to know it
    public interface IAnimationData
    {
        AnimationClip AnimationClip { get; }
        ReadOnlySpan<IConnectorFlag> Flags { get; }

        // Real duration of one play in seconds: the clip length by default
        float PlaySeconds => AnimationClip != null ? AnimationClip.length : 0f;

        // What the clip does at its end: Loop and Hold keep the action running until something ends it
        AnimationEnd EndMode => AnimationEnd.Stop;
    }
}
