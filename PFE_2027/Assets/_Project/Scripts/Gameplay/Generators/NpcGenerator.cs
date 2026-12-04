using Helteix.Tools;
using Helteix.Tools.Phases;
using PFE.Core.Scripts.DataMapping;
using PFE.Gameplay.Scripts.Components;
using UnityEngine;
using UnityEngine.Pool;
using PFE.Core.Area;
using PFE.Core.ECS;
using PFE.Core.NPCs.Pilgrims;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.CrossRoadGameModes.Phases.Battles;
using PFE.Gameplay.CrossRoadGameModes.Phases.Generations;
using PFE.Gameplay.Npcs;
using PFE.Gameplay.Areas;
using PFE.Gameplay.Entities;

namespace PFE.Gameplay.Generators
{
    // Spawns every NPC of the area up front (no Instantiate during the fight), then reveals them one by one
    // as the pilgrim progresses along its path.
    public class NpcGenerator : MonoBehaviour, 
        IPhaseListener<CleanupPhase>,
        IPhaseListener<GenerateNpcPhase>
    {
        [SerializeField]
        private Transform container;

        private NpcManager npcManager;

        private void OnEnable()
        {
            this.Register<CleanupPhase>();
            this.Register<GenerateNpcPhase>();
            
            PendingNpcSystem.OnNpcActivate += OnNpcActivate;
        }
        private void OnDisable()
        {
            this.Unregister<CleanupPhase>();
            this.Unregister<GenerateNpcPhase>();
            
            PendingNpcSystem.OnNpcActivate -= OnNpcActivate;
        }
        
        private void OnNpcActivate(Entity entity)
        {
            npcManager?.runtimeEntityRegistry.GetRef(entity.id).SetActive();
        }

        // ---------------------CLEANUP & GENERATION------------------------------

        void IPhaseListener<CleanupPhase>.OnPhaseBegin(CleanupPhase phase)
        {
            phase.SetResult(true);
        }

        void IPhaseListener<CleanupPhase>.OnPhaseEnd(CleanupPhase phase)
        {
        }
        
        void IPhaseListener<GenerateNpcPhase>.OnPhaseBegin(GenerateNpcPhase phase)
        {
            container.ClearChildren();
            
            IRuntimeArea runtimeArea = phase.currentRuntimeArea;
            if (runtimeArea == null)
            {
                phase.SetResult(false);
                return;
            }

            var context = phase.gameModeContext;
            npcManager = context.NpcManager;
            
            for (int i = 0; i < phase.SpawnedNpcs.Count; i++)
            {
                var spawnedNpc = phase.SpawnedNpcs[i];
                Spawn(spawnedNpc, runtimeArea, context);
            }
            
            phase.SetResult(true);
        }

        void IPhaseListener<GenerateNpcPhase>.OnPhaseEnd(GenerateNpcPhase phase)
        {
        }
        
        private void Spawn(GenerateNpcPhase.SpawnedNpc spawnedNpc, IRuntimeArea runtimeArea, CrossRoadGameModeContext context)
        {
            var spawnPoint = spawnedNpc.spawnPoint;
            var entity = spawnedNpc.entity;
            
            if (!runtimeArea.TryGetAnchor(spawnPoint.AnchorId, out Transform anchor))
            {
                Debug.LogWarning($"[NpcGenerator] Spawn anchor '{spawnPoint.AnchorId}' not found in the current area.", this);
                context.gameMode.World.DestroyEntity(entity);
                return;
            }

            Transform runtimeNpc = spawnPoint.Npc.Prefab.InstantiatePrefab();
            runtimeNpc.SetPositionAndRotation(anchor.position, anchor.rotation);
            runtimeNpc.SetParent(container);

            if (!runtimeNpc.TryGetComponent<IRuntimeEntity>(out var runtimeEntity))
            {
                Debug.LogError($"[NpcGenerator] '{runtimeNpc.name}' has no runtime", this);
                Destroy(runtimeNpc.gameObject);
                context.gameMode.World.DestroyEntity(entity);
                return;
            }

            context.NpcManager.Bind(entity, runtimeEntity);

            // Inactive entity (e.g. waiting for Fe-Ynn's progression): its body stays hidden until OnNpcActivate
            if (!context.gameMode.World.IsActive(entity))
                runtimeNpc.gameObject.SetActive(false);
        }
    }
}
