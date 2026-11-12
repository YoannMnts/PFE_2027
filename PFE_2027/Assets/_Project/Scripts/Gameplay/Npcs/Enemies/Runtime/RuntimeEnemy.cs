using PFE.Core.Scripts.ECS;
using PFE.Core.Scripts.Enemy;
using PFE.Gameplay.Scripts.Components;
using PFE.Gameplay.Scripts.CrossRoadGameModes;
using PFE.Gameplay.Scripts.Interactions;
using PFE.Gameplay.Scripts.NPCs;
using PFE.Gameplay.Scripts.Pilgrims;
using UnityEngine;
using PFE.Core.NPCs.Enemy;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.Interactions;
using PFE.Gameplay.Npcs.Pilgrims;

namespace PFE.Gameplay.Npcs.Enemies
{
    public abstract class RuntimeEnemy : RuntimeNpc<EnemyData>, IInteractable
    {
        // Also runs when the NpcGenerator reveals the enemy (SetActive(true)), the instance exists by then
        private void OnEnable() => Follow();
        private void OnDisable() => UnFollow();

        protected override void OnDisable()
        {
            base.OnDisable();
            Follow(null);
        }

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
