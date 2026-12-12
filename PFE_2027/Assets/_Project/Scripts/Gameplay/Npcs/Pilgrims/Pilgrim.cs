using CustomECS;
using PFE.Core.Characters.Pilgrims;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.Components;
using PFE.Gameplay.Scripts.NPCs;
using UnityEngine;

namespace PFE.Gameplay.Npcs.Pilgrims
{
    // Stateless pilgrim behaviour, its state (position...) lives in PilgrimInstance
    public partial class Pilgrim : Npc<PilgrimData>
    {
        public override void SetupEntity(PilgrimData data, EntitySetupContext context)
        {
            base.SetupEntity(data, context);

            var address = context.address;
            address.AddComponent(new FeYnnTagComponent());
            address.AddComponent(new LeashCenterTag());
            address.AddComponent(new AIMovementComponent());
            address.AddComponent(new FollowSplineComponent(data.TargetPositionDistance));
        }
    }
}
