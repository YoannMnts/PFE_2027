using CustomECS;
using Helteix.Tools.Phases;
using Helteix.Tools.Phases.Listeners;
using PFE.Core.InteractableObjects;
using PFE.Core.Scripts.DataMapping;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires;
using UnityEngine;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Inventories;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.NPCs;

namespace PFE.Gameplay.Interactions
{
    public class RuntimeChest : MonoPhaseListener<WaitForRestPhase>, IRuntimeEntity, IInteractable
    {
        [SerializeField]
        private ChestData chestData;
        public EntityAddress Address { get; private set; }
        
        public void LaunchInteract()
        {
            var inventoryPhase = new InventoryPhase();
            inventoryPhase.Run();
            Debug.Log("Runtime chest launched");
        }

        protected override void OnPhaseBegin(WaitForRestPhase phase)
        {
            base.OnPhaseBegin(phase);
            var world = phase.gameModeContext.gameMode.World;

            var entity = world.CreateEntity();
            
            if(!chestData.TryGet(out IInteractableObjectContainer container))
                return;

            Address = new EntityAddress(world, entity);
            var setupContext = new EntitySetupContext(phase.gameModeContext, Address);
            container.Setup(chestData, setupContext);
            
            if(Address.TryGetComponentRef<InteractableTagComponent>(out var interactRef))
                interactRef.GetValue().SetInteraction(LaunchInteract);
        }
    }
}