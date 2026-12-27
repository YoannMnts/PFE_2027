using System;
using AnimationConnector;
using UnityEngine;

namespace PFE.Core.ConnectAnimations
{
    // Moves the owner while its window lasts: Distance meters along where it faces when the window opens.
    // ProgressOverWindow: X range stretched over the window, Y = part of Distance travelled (last key = 100%).
    [Serializable]
    public class Displacement : IConnectorFlag
    {
        [field: SerializeField]
        public TimeWindow Window { get; private set; }

        [field: SerializeField, Min(0f)]
        public float Distance { get; private set; }

        [field: SerializeField]
        public AnimationCurve ProgressOverWindow { get; private set; }
    }
}
