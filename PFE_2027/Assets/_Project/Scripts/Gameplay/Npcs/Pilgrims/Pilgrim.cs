using CustomECS;
using Helteix.ChanneledProperties;
using PFE.Core.Characters.Pilgrims;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.Components;
using PFE.Gameplay.Scripts.NPCs;
using UnityEngine;

namespace PFE.Gameplay.Npcs.Pilgrims
{
    public partial class Pilgrim : Npc<PilgrimData>
    {
        public override void SetupEntity(PilgrimData data, EntitySetupContext context)
        {
            base.SetupEntity(data, context);

            var address = context.address;
            address.AddComponent(new FeYnnTagComponent());
            address.AddComponent(new AIMovementComponent());
            address.AddComponent(new FollowSplineComponent(data.TargetPositionDistance));
            address.AddComponent(new CapacityContainerComponent(data.CompetenceData));
            address.AddComponent(new InteractableTagComponent());
        }
    }
}
