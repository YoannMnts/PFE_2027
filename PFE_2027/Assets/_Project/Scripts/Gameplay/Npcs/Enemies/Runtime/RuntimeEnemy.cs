using PFE.Core.NPCs.Enemy;
using PFE.Gameplay.Interactions;

namespace PFE.Gameplay.Npcs.Enemies
{
    public abstract class RuntimeEnemy : RuntimeNpc<EnemyData>, IInteractable
    {
        // Also runs when the NpcGenerator reveals the enemy (SetActive(true)), the instance exists by then
        protected override void OnEnable() => Follow();
        protected override void OnDisable() => UnFollow();
        

        // The first OnEnable runs during the instantiation, before the instance is plugged

        private void Follow()
        {
            //TODO refaire le follow du pilgrim
        }
        
        private void UnFollow()
        {
        }
        
        public void LaunchInteract()
        {
        }
    }
}
