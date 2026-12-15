using System;
using CustomECS;
using Helteix.Tools.Phases.Listeners;
using PFE.Gameplay.CrossRoadGameModes.Phases.Generations;
using PFE.Gameplay.Entities;
using UnityEngine;
using UnityEngine.Serialization;

namespace PFE.Gameplay.Interactions
{
    public abstract class RuntimeInteractableObject : MonoPhaseListener<GenerateInteractablePhase>, IRuntimeEntity, IInteractable
    {
        public EntityAddress Address { get; private set; }

        protected override void OnPhaseBegin(GenerateInteractablePhase phase)
        {
            base.OnPhaseBegin(phase);
            
            if(Address.IsValid)
                return;

            var world = phase.context.gameMode.World;
            Address = new EntityAddress(world, world.CreateEntity());
            
            SetupEntity(Address);
            
            if(Address.TryGetComponentRef<InteractableTagComponent>(out var interactableTagRef))
                interactableTagRef.GetValue().SetInteraction(LaunchInteract);
        }

        private void SetupEntity(EntityAddress address)
        {
            var positionComponent = new PositionComponent();
            positionComponent.UpdateCurrentPosition(transform.position);
            
            address.AddComponent(positionComponent);
            address.AddComponent(new InteractableTagComponent());
        }

        public abstract void LaunchInteract();

        private void OnDestroy()
        {
            if(Address.IsValid && Address.world.IsAlive(Address.entity))
                Address.world.DestroyEntity(Address.entity);
            
            Address = EntityAddress.None;
        }
    }
}