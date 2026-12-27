using System;
using Ami.BroAudio;
using AnimationConnector;
using UnityEngine;

namespace PFE.Core.ConnectAnimations
{
    [Serializable]
    public class SfxLauncher : IFrameFlag
    {
        [field: SerializeField, Range(0f, 1f)]
        public float Frame { get; private set; }
        
        [field: SerializeField]
        public SoundID Clip { get; private set; }

    }
}