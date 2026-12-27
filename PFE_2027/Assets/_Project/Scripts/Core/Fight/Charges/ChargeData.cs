
using AnimationConnector;
using Sirenix.OdinInspector;
using UnityEngine;
using PFE.Core.ConnectAnimations;

namespace PFE.Core.Fight.Charges
{
    // One level of a charge, played while the input is held: it stays on its last frame until the release, or until
    // its own ChargeUp flag (Frame 1) sends it to the next level. Releasing brings out its Release.
    // Expected flags: ChargeUp if it has a next level, MovementLock to stand still.
    [CreateAssetMenu(menuName = "PFE/Actions/Charge", fileName = "Charge")]
    public class ChargeData : AnimationData
    {
        // Action that comes out when the input is released while this level plays
        [field: SerializeField, BoxGroup("Charge")]
        public AnimationData Release { get; private set; }
        
        // Time (in seconds) after the end of the dash before the next one is allowed
        [field: SerializeField, BoxGroup("Metrics"), Min(0f)]
        public float Cooldown { get; private set; } = 0.4f;

        // A level waits for the release on its last frame
        public override AnimationEnd EndMode => AnimationEnd.Hold;
    }
}
