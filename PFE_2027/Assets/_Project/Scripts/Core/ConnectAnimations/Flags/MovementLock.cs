using System;
using AnimationConnector;
using UnityEngine;

namespace PFE.Core.ConnectAnimations
{
    // No movement while its window is open (0 to 1 = the whole action)
    [Serializable]
    public class MovementLock : IConnectorFlag
    {
        [field: SerializeField]
        public TimeWindow Window { get; private set; }
    }
}
