using CustomECS;
using PFE.Core.Fight.Pushbacks;
using PFE.Gameplay.Scripts.Components;
using UnityEngine;

namespace PFE.Gameplay.Entities
{
    // Aim assist for "knockback into knockback": bends a knockback toward the NPC closest to the axis of a cone
    // around its direction. Reads the positions from the ECS (AIMovementComponent.CurrentPosition), no physics query.
    public static class KnockbackRedirect
    {
        private const float MIN_DISTANCE_SQR = 0.0001f;

        // Fe-Ynn can't be aimed at
        private static readonly EntityQuery CANDIDATES = EntityQuery.Base
            .WithAll<NpcTagComponent>()
            .WithAll<AIMovementComponent>()
            .Without<FeYnnTagComponent>();

        // Returns the original direction (flat, normalized) when nobody is in the cone
        public static Vector3 Redirect(World world, Entity self, Vector3 origin, Vector3 direction, KnockbackRedirectData redirect)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < MIN_DISTANCE_SQR)
                return direction;

            Vector3 axis = direction.normalized;
            float rangeSqr = redirect.Range * redirect.Range;

            // Only targets inside the cone can beat it; then the highest dot wins (smallest angle to the axis)
            float bestDot = Mathf.Cos(redirect.HalfAngle * Mathf.Deg2Rad);
            Vector3 bestDirection = axis;

            // Active only: a hidden pending NPC still has a stale position
            foreach (var candidate in world.Query(CANDIDATES, onlyActive: true))
            {
                if (candidate.entity == self || !candidate.TryGetComponent(out PositionComponent positionComponent))
                    continue;

                Vector3 toOther = positionComponent.CurrentPosition - origin;
                toOther.y = 0f;

                float distanceSqr = toOther.sqrMagnitude;
                if (distanceSqr < MIN_DISTANCE_SQR || distanceSqr > rangeSqr)
                    continue;

                Vector3 toOtherDirection = toOther / Mathf.Sqrt(distanceSqr);
                float dot = Vector3.Dot(axis, toOtherDirection);
                if (dot < bestDot)
                    continue;

                bestDot = dot;
                bestDirection = toOtherDirection;
            }

            return bestDirection;
        }
    }
}
