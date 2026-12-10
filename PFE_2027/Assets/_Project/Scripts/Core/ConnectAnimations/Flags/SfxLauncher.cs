using System;
using Ami.BroAudio;
using Sirenix.OdinInspector.Editor;
using UnityEngine;

namespace PFE.Core.ConnectAnimations
{
    [Serializable]
    public struct SfxLauncher : IFrameFlag
    {
        [field: SerializeField]
        public FrameEvent Event { get; private set; }
        
        [field: SerializeField]
        public SoundID Clip { get; private set; }

    }
}