using CustomECS;
using UnityEngine;

namespace PFE.Gameplay.Entities
{
    // Handles the focus requests: lock on the best enemy, unlock, switch towards a direction.
    // A target that is no longer active (dead, destroyed, deactivated) is replaced by the best one where the puppet looks.
    [UpdateSystem]
    public struct FocusSystem : ISystem
    {
        private const float MIN_SQR_DISTANCE = 0.0001f;

        //owner
        private static readonly EntityQuery FOCUSER_QUERY = EntityQuery.Base
            .WithAll<FocusComponent>()
            .WithAll<PositionComponent>()
            .WithAll<FacingComponent>();

        //target
        private static readonly EntityQuery FOCUSABLE_QUERY = EntityQuery.Base
            .WithAll<FocusableTagComponent>()
            .WithAll<PlayerAllyComponent>()
            .WithAll<PositionComponent>();

        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            var world = worldState.world;

            foreach (var address in world.Query(FOCUSER_QUERY))
            {
                if (!address.TryGetComponentRef<FocusComponent>(out var focusRef)
                    || !address.TryGetComponent<PositionComponent>(out var position)
                    || !address.TryGetComponent<FacingComponent>(out var facing))
                    continue;

                ref var focus = ref focusRef.GetValue();

                // Target lost (dead, destroyed, deactivated): lock on the best one where the puppet looks,
                // unlock only if nothing is in range
                if (focus.IsLocked && !world.IsActive(focus.Target))
                {
                    Entity next = FindBestTarget(world, focus, position.CurrentPosition, facing.Forward, Entity.None);
                    SetTarget(world, ref focus, next);
                }

                if (focus.ToggleRequested)
                {
                    Entity next = focus.IsLocked
                        ? Entity.None
                        : FindBestTarget(world, focus, position.CurrentPosition, facing.Forward, Entity.None);
                    SetTarget(world, ref focus, next);
                }
                else if (focus.IsLocked && focus.SwitchDirection != Vector3.zero)
                {
                    // Nothing in that direction: keep the current target
                    Entity next = FindBestTarget(world, focus, position.CurrentPosition, focus.SwitchDirection, focus.Target);
                    if (next.IsValid)
                        SetTarget(world, ref focus, next);
                }

                focus.ClearRequests();
            }
        }

        // Lowest cost among the active enemies in the radius. Both parts in [0, 1]: 0 = straight ahead / right next to it
        private static Entity FindBestTarget(World world, in FocusComponent focus, Vector3 origin, Vector3 forward, Entity exclude)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude < MIN_SQR_DISTANCE)
                return Entity.None;

            Entity best = Entity.None;
            float bestCost = float.MaxValue;
            float sqrRadius = focus.radius * focus.radius;

            foreach (var address in world.Query(FOCUSABLE_QUERY, true))
            {
                if (address.entity == exclude)
                    continue;

                if (!address.TryGetComponent<PlayerAllyComponent>(out var ally) || ally.isPlayerAlly)
                    continue;

                if (!address.TryGetComponent<PositionComponent>(out var targetPosition))
                    continue;

                Vector3 toTarget = targetPosition.CurrentPosition - origin;
                toTarget.y = 0f;

                float sqrDistance = toTarget.sqrMagnitude;
                if (sqrDistance < MIN_SQR_DISTANCE || sqrDistance > sqrRadius)
                    continue;

                float angle01 = Vector3.Angle(forward, toTarget) / 180f;
                float distance01 = Mathf.Sqrt(sqrDistance) / focus.radius;
                float cost = angle01 * focus.angleWeight + distance01 * focus.distanceWeight;

                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = address.entity;
                }
            }

            return best;
        }

        // Moves the lock and updates the "focused" display of the old and new targets
        private static void SetTarget(World world, ref FocusComponent focus, Entity target)
        {
            if (world.TryGetComponent<FocusableTagComponent>(focus.Target, out var previous))
                previous.Invoke(false);

            focus.SetTarget(target);

            if (world.TryGetComponent<FocusableTagComponent>(target, out var next))
                next.Invoke(true);
        }
    }
}
