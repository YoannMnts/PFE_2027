using System;
using UnityEngine;
using PFE.Core.Fight.Charges;

namespace PFE.Core.ConnectAnimations
{
    // Read by AnimationRunner.TryBeginCharge: the action can be charged, starting with this level.
    // On release, the Release of the level playing comes out (none: the owner plays the action itself).
    [Serializable]
    public struct ChargeUp : IAnimationFlag
    {
        [field: SerializeField]
        public ChargeData Charge { get; private set; }
    }
}
