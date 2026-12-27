

using Sirenix.OdinInspector;
using UnityEngine;
using PFE.Core.ConnectAnimations;
using PFE.Core.Fight.Charges;

namespace PFE.Core.Fight.Dashes
{
    // Dash of a character: played like an attack (animation, windows). Its movement comes from a Displacement window,
    // a Combo window can chain it into an attack.
    [CreateAssetMenu(menuName = "PFE/Actions/Dash", fileName = "Dash")]
    public class DashData : AnimationData
    {
        // Real duration of the dash in seconds (the clip is sped up or slowed down), 0 = length of the clip
        [field: SerializeField, BoxGroup("Dash"), Min(0f)]
        public float Duration { get; private set; }
        
        
        // Charge level the player goes straight into when this dash hits: its Release comes out on the next release
        // (empty: a hit doesn't chain)
        [field: SerializeField, BoxGroup("Charge")]
        public ChargeData ChargeOnHit { get; private set; }
        
        public override float PlayDuration => Duration > 0f ? Duration : -1f;
    }
}
