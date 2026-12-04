using System.Collections.Generic;
using System.Threading;
using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.Area;
using PFE.Core.ECS;
using PFE.Core.NPCs;
using PFE.Gameplay.Areas;
using PFE.Gameplay.Scripts.Components;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Generations
{
    public class GenerateNpcPhase : PhaseCompletionSource<bool>
    {
        public struct SpawnedNpc
        {
            public readonly Entity entity;
            public readonly SpawnPoint spawnPoint;

            public SpawnedNpc(Entity entity, SpawnPoint spawnPoint)
            {
                this.entity = entity;
                this.spawnPoint = spawnPoint;
            }
        }
        
        public IReadOnlyList<SpawnedNpc> SpawnedNpcs => spawnedNpcs;
        
        public readonly IAreaData areaData;
        public readonly IRuntimeArea currentRuntimeArea;
        
        public readonly CrossRoadGameModeContext gameModeContext;
        private readonly List<SpawnedNpc> spawnedNpcs = new();

        public GenerateNpcPhase(CrossRoadGameModeContext gameModeContext, IAreaData areaData, IRuntimeArea currentRuntimeArea)
        {
            this.areaData = areaData;
            this.currentRuntimeArea = currentRuntimeArea;
            this.gameModeContext = gameModeContext;
        }
        
        protected override Awaitable Initialize(CancellationToken token)
        {
            var npcManager = gameModeContext.NpcManager;

            foreach (var spawnPoint in areaData.SpawnPoints)
            {
                var npcData = spawnPoint.Npc;
                var progressionGoal = spawnPoint.Progression;

                if (!npcManager.TryCreate(npcData, out var npcAddress))
                {
                    Debug.LogError($"[GenerateNpcPhase] Can't create an entity for {npcData} with GUID {npcData.ID}");
                    continue;
                }

                if (progressionGoal > 0)
                {
                    npcAddress.AddComponent<PendingNpcComponent>(new(progressionGoal));
                    npcAddress.Deactivate();
                }
                
                spawnedNpcs.Add(new SpawnedNpc(npcAddress.entity, spawnPoint));
            }
            
            return base.Initialize(token);
        }
    }
}
