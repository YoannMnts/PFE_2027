

using AnimationConnector;
using UnityEngine.AI;
using PFE.Gameplay.ConnectAnimations;

namespace PFE.Gameplay.Npcs
{
    public interface IRuntimeNpc : IDamageable
    {
        public NavMeshAgent NavMeshAgent { get; }
        public bool IsKnockedBack { get; }
        public AnimationRunner AnimationRunner { get; }
        public void ApplyKnockback(in KnockbackRequest request);
        public void SetFocusTarget(bool active);
    }
}
