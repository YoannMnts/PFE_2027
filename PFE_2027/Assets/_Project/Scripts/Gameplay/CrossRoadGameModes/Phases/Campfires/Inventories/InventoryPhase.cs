using System.Collections.Generic;
using System.Threading;
using CustomECS;
using Helteix.Tools.Phases;
using PFE.Core.Fight.Competences;
using PFE.Gameplay.Entities;
using UnityEngine;
using UnityEngine.PlayerLoop;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Inventories
{
    public class InventoryPhase : PhaseCompletionSource<bool>
    {
        private World world;
        public IReadOnlyList<CompetenceData> allCompetences;

        
        public InventoryPhase(World world)
        {
            this.world = world;
        }
        
        
        protected override Awaitable Initialize(CancellationToken token)
        {
            var query = EntityQuery.Base.
                WithAll<FeYnnTagComponent>().
                WithAll<CapacityContainerComponent>();
            
            foreach (var address in world.Query(query))
            {
                if (!address.TryGetComponent<FeYnnTagComponent>(out var container) || 
                    !address.TryGetComponent<CapacityContainerComponent>(out var competences))
                {
                    continue;
                }

                allCompetences = competences.CompetenceDatas;
                

            }
            
            return base.Initialize(token);
        }
    }
}