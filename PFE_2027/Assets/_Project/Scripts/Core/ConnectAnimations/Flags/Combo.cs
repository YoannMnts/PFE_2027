using System;
using AnimationConnector;
using UnityEngine;
using PFE.Core.Fight;

namespace PFE.Core.ConnectAnimations
{
    // While its window is open, an attack request chains into NextAttack
    [Serializable]
    public class Combo : IConnectorFlag
    {
        [field: SerializeField]
        public TimeWindow Window { get; private set; }

        [field: SerializeField] 
        public AttackData NextAttack { get; private set; }
    }
}
