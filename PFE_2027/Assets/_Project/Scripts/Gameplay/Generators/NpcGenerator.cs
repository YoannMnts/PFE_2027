using CustomECS;
using Helteix.Tools;
using Helteix.Tools.Phases;
using Helteix.Tools.Phases.Listeners;
using PFE.Core.Scripts.DataMapping;
using PFE.Gameplay.Scripts.Components;
using UnityEngine;
using UnityEngine.Pool;
using PFE.Core.Area;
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
    public class NpcGenerator : MonoPhaseListener<GenerateCharacterPhase>
    {
        [SerializeField]
        private Transform container;

        private CharacterManager characterManager;

        protected override void OnEnable()
        {
            base.OnEnable();
            PendingNpcSystem.OnNpcActivate += OnNpcActivate;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            PendingNpcSystem.OnNpcActivate -= OnNpcActivate;
        }
        
        private void OnNpcActivate(Entity entity)
        {
            characterManager?.runtimeEntityRegistry.GetRef(entity.id).SetActive();
        }

        // ---------------------GENERATION------------------------------
        protected override void OnPhaseBegin(GenerateCharacterPhase phase)
        {
            base.OnPhaseBegin(phase);

            // A temporary area keeps the NPCs of the area below: nothing is cleared, and its own NPCs live under
            // its root, so releasing the area destroys them with it (and their entities, see RuntimeNpc.OnDestroy)
            if (!phase.isTemporary)
                container.ClearChildren();
            
            IRuntimeArea runtimeArea = phase.currentRuntimeArea;
            if (runtimeArea == null)
            {
                phase.SetResult(false);
                return;
            }

            var context = phase.gameModeContext;
            characterManager = context.CharacterManager;
            
            Transform parent = phase.isTemporary ? runtimeArea.Root : container;
            for (int i = 0; i < phase.SpawnedNpcs.Count; i++)
            {
                var spawnedNpc = phase.SpawnedNpcs[i];
                Spawn(spawnedNpc, runtimeArea, context, parent);
            }
            
            phase.SetResult(true);
        }
        
        
        private void Spawn(GenerateCharacterPhase.SpawnedNpc spawnedNpc, IRuntimeArea runtimeArea, CrossRoadGameModeContext context, Transform parent)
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
            runtimeNpc.SetParent(parent);

            if (!runtimeNpc.TryGetComponent<IRuntimeCharacterEntity>(out var runtimeEntity))
            {
                Debug.LogError($"[NpcGenerator] '{runtimeNpc.name}' has no runtime", this);
                Destroy(runtimeNpc.gameObject);
                context.gameMode.World.DestroyEntity(entity);
                return;
            }

            context.CharacterManager.Bind(entity, runtimeEntity);

            // Inactive entity (e.g. waiting for Fe-Ynn's progression): its body stays hidden until OnNpcActivate
            if (!context.gameMode.World.IsActive(entity))
                runtimeNpc.gameObject.SetActive(false);
        }
    }
}
