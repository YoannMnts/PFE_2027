using System.Collections.Generic;
using System.Threading;
using CustomECS;
using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.Area;
using PFE.Gameplay.Areas;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.Components;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Generations
{
    public class GenerateCharacterPhase : PhaseCompletionSource<bool>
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
        public readonly bool isTemporary;
        private readonly List<SpawnedNpc> spawnedNpcs = new();

        public GenerateCharacterPhase(CrossRoadGameModeContext gameModeContext, IAreaData areaData,
            IRuntimeArea currentRuntimeArea, bool isTemporary = false)
        {
            this.areaData = areaData;
            this.currentRuntimeArea = currentRuntimeArea;
            this.gameModeContext = gameModeContext;
            this.isTemporary = isTemporary;
        }
        
        protected override Awaitable Initialize(CancellationToken token)
        {
            var characterManager = gameModeContext.CharacterManager;
            var feYnnAddress = EntityAddress.None;
            
            foreach (var spawnPoint in areaData.SpawnPoints)
            {
                var npcData = spawnPoint.Npc;
                var progressionGoal = spawnPoint.Progression;

                if (!characterManager.TryCreate(npcData, out var npcAddress))
                {
                    Debug.LogError($"[GenerateNpcPhase] Can't create an entity for {npcData} with GUID {npcData.ID}");
                    continue;
                }
                
                if(npcAddress.TryGetComponent<FeYnnTagComponent>(out var _))
                    feYnnAddress = npcAddress;

                if (progressionGoal > 0)
                {
                    npcAddress.AddComponent<PendingNpcComponent>(new(progressionGoal));
                    npcAddress.Deactivate();
                }
                
                spawnedNpcs.Add(new SpawnedNpc(npcAddress.entity, spawnPoint));
            }

            // A temporary area (dialogue) only adds its own NPCs on top of the current one: the fight setup
            // and the player's puppet belong to the area below, which is still there
            if (isTemporary)
                return base.Initialize(token);

            var enemyQuery = EntityQuery.Base.WithAll<FollowTargetComponent>().WithAll<PlayerAllyComponent>();
            var world = characterManager.World;
            
            if (feYnnAddress.entity == Entity.None)
                Debug.LogError($"[GenerateCharacterPhase] FeYnn entity not found");
            
            if(!feYnnAddress.TryGetComponent<NpcTagComponent>(out var feYnnNpcTagComponent))
                return base.Initialize(token);

            var feYnnKey = feYnnNpcTagComponent.key;
            
            foreach (var address in world.Query(enemyQuery))
            {
                if(!address.TryGetComponent<PlayerAllyComponent>(out var playerAlly))
                    continue;
                
                if(playerAlly.isPlayerAlly)
                    continue;
                
                if(!address.TryGetComponentRef<FollowTargetComponent>(out var followTargetRef))
                    continue;
                
                ref var followTarget = ref followTargetRef.GetValue();
                followTarget.AssignTarget(feYnnKey, feYnnAddress.entity);
            }

            foreach (var player in gameModeContext.gameMode.Players)
            {
                var playerData = player.Data;
                if(!characterManager.TryCreate(playerData, out var playerAddress))
                    continue;
                
                player.SetPuppet(playerAddress.entity);
            }
            
            return base.Initialize(token);
        }
    }
}
