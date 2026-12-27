using System;
using AnimationConnector;
using Sirenix.OdinInspector;
using UnityEngine;
using PFE.Core.Databases;

namespace PFE.Core.ConnectAnimations
{
    // Data synchronised with an animation clip: one list of flags, each active during its Window: a part of the clip
    // (Hitbox, Combo, Displacement...) or a single moment (SfxLauncher, ChargeUp).
    // The clip is played directly (ActionAnimator), it doesn't need any state in the Animator.
    public abstract class AnimationData : GameDatabaseObject, IAnimationData
    {
        [field: SerializeField, BoxGroup("Animation")]
        public AnimationClip AnimationClip { get; private set; }

        [SerializeReference, BoxGroup("Flags")]
        private IConnectorFlag[] flags = Array.Empty<IConnectorFlag>();

        public ReadOnlySpan<IConnectorFlag> Flags => flags;

        // Real duration of the animation in seconds; negative = length of the clip
        public virtual float PlayDuration => -1f;

        // Real duration of the animation in seconds: PlayDuration, or the clip length
        public float PlaySeconds => PlayDuration > 0f ? PlayDuration : AnimationClip != null ? AnimationClip.length : 0f;

        // What the clip does at its end (IAnimationData): stops by default
        public virtual AnimationEnd EndMode => AnimationEnd.Stop;
    }
}
