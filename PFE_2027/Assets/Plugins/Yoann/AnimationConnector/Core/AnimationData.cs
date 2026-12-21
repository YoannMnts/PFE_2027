using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace AnimationConnector
{
    public abstract class AnimationData : ScriptableObject
    {
        [field: SerializeField, BoxGroup("Animation")]
        public AnimationClip AnimationClip { get; private set; }

        [SerializeReference, BoxGroup("Flags")]
        private IConnectorFlag[] flags = Array.Empty<IConnectorFlag>();

        public ReadOnlySpan<IConnectorFlag> Flags => flags;
    }
}