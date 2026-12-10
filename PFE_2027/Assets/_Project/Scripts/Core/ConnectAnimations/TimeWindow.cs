using System;
using UnityEngine;

namespace PFE.Core.ConnectAnimations
{
    [Serializable]
    public struct TimeWindow
    {
        [field: SerializeField, Range(0f, 1f)]
        public float Start { get; private set; }
        
        [field: SerializeField, Range(0f, 1f)]
        public float End { get; private set; }
        
        public bool IsContains(float t)
        {
            return t >= Start && t <= End;
        }

        public bool Overlaps(float previousT, float currentT)
        {
            return Start <= currentT && End > previousT;
        }
    }
}