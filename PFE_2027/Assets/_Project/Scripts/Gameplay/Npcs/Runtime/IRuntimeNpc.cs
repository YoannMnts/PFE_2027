

using UnityEngine.AI;
using PFE.Gameplay.ConnectAnimations;
using PFE.Gameplay.CrossRoadGameModes;

namespace PFE.Gameplay.Npcs
{
    public interface IRuntimeNpc : IDamageable
    {
        public NavMeshAgent NavMeshAgent { get; }
        public bool IsKnockedBack { get; }
        public AnimationRunner AnimationRunner { get; }
        public void ApplyKnockback(in KnockbackRequest request);
    }
}
