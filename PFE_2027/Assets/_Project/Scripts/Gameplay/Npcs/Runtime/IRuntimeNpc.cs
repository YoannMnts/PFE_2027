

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
    
    public interface IRuntimeNpc<TInstance> : IRuntimeNpc
        where TInstance : class, INpcInstance
    {
        public TInstance Instance { get; }
        public void Setup(CrossRoadGameModeContext context ,TInstance instance);
    }
}
