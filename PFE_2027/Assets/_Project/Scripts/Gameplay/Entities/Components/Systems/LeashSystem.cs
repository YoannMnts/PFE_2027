using CustomECS;

namespace PFE.Gameplay.Entities
{
    // Centers every leash on the pilgrim (Fe-Ynn). No pilgrim in the World: every leash is released.
    [UpdateSystem]
    public struct LeashSystem : ISystem
    {
        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            var world = worldState.world;

            bool hasCenter = false;
            PositionComponent positionComponent = default;

            var centerQuery = EntityQuery.Base.WithAll<LeashCenterTag>().WithAll<PositionComponent>();
            foreach (var centerAddress in world.Query(centerQuery))
            {
                hasCenter = centerAddress.TryGetComponent(out positionComponent);
                if (hasCenter)
                    break;
            }

            var leashQuery = EntityQuery.Base.WithAll<LeashComponent>();
            foreach (var address in world.Query(leashQuery))
            {
                if (!address.TryGetComponentRef<LeashComponent>(out var leashRef))
                    continue;

                ref var leash = ref leashRef.GetValue();
                if (hasCenter)
                    leash.SetCenter(positionComponent.CurrentPosition);
                else
                    leash.Release();
            }
        }
    }
}
