using System;
using UnityEngine;

namespace PFE.Core.ConnectAnimations
{
    [Serializable]
    public struct FrameEvent
    {
        [field: SerializeField, Range(0f, 1f)]
        public float LaunchFrame { get; private set; }
        
        public bool IsOverlaped(float previousT, float currentT)
        {
            return LaunchFrame <= currentT && LaunchFrame > previousT;
        }
        
    }
}