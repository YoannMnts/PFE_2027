using CustomECS;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.Entities;

namespace PFE.Gameplay.Npcs.Pilgrims
{
    public class DummyRoadRuntimePilgrim : RoadRuntimePilgrim
    {
        public override void LaunchInteract()
        {
            
        }

        protected override void Update()
        {
            base.Update();
            if(!Address.TryGetComponent<LeashCenterTag>(out _))
                return;
            
            Address.RemoveComponent<LeashCenterTag>();
        }
    }
}