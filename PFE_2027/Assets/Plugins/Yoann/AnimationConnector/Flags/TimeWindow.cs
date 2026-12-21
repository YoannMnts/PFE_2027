using System;
using UnityEngine;

namespace AnimationConnector
{
    // Normalized range of the clip [0, 1] in which a flag is active. Start == End: an instant
    [Serializable]
    public struct TimeWindow
    {
        public static readonly TimeWindow WHOLE = new(0f, 1f);

        [field: SerializeField, Range(0f, 1f)]
        public float Start { get; private set; }

        [field: SerializeField, Range(0f, 1f)]
        public float End { get; private set; }

        public TimeWindow(float start, float end)
        {
            Start = start;
            End = end;
        }

        // An instant: opens and closes on the tick that crosses it
        public static TimeWindow At(float time) => new(time, time);

        public bool IsContains(float t) => t >= Start && t <= End;

        // Crossed between two ticks: also catches a window shorter than a frame
        public bool Overlaps(float previousT, float currentT) => Start <= currentT && End > previousT;
    }
}
