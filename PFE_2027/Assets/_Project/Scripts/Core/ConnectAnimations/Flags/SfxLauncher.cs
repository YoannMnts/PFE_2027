using System;
using Ami.BroAudio;
using Sirenix.OdinInspector.Editor;
using UnityEngine;

namespace PFE.Core.ConnectAnimations
{
    [Serializable]
    public struct SfxLauncher : ITimedFlag
    {
        [field: SerializeField]
        public TimeWindow Window { get; private set; }
        
        [field: SerializeField]
        public SoundID Clip { get; private set; }
    }
}