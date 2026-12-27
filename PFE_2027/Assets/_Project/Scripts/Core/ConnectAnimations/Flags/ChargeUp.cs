using System;
using AnimationConnector;
using UnityEngine;
using PFE.Core.Fight.Charges;

namespace PFE.Core.ConnectAnimations
{
    // Before going on, the action goes through this charge level when the clip crosses Frame (ChargeUpHandler):
    // 0 on a dash, the charge starts at once; 1 on a charge level, the next level once its animation is done.
    // On release, the Release of the level playing comes out.
    [Serializable]
    public class ChargeUp : IFrameFlag
    {
        [field: SerializeField]
        public ChargeData Charge { get; private set; }

        [field: SerializeField, Range(0f, 1f)]
        public float Frame { get; private set; }
    }
}
