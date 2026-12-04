using PFE.Core.ECS;
using PFE.Core.ECS.Attributes;
using PFE.Gameplay.Scripts.Components;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace PFE.Gameplay.Entities
{
    [UpdateIn(LoopType.FixedUpdate)]
    public class FollowSplineSystem : ISystem
    {
        public void OnUpdate(World world, float deltaTime)
        {
            var query = EntityQuery.Base.WithAll<FollowSplineComponent>().WithAll<AIMovementComponent>();
            foreach (var address in world.Query(query))
            {
                // Refs, not copies: the values are written back into the stores
                if (!address.TryGetComponentRef<FollowSplineComponent>(out var followSplineRef)
                    || !address.TryGetComponentRef<AIMovementComponent>(out var movementRef))
                    continue;

                ref var followSpline = ref followSplineRef.GetValue();
                ref var movement = ref movementRef.GetValue();

                if (followSpline.TryGetSplineContainer(out var splineContainer))
                    continue;

                var goal = Evaluate(splineContainer, movement.CurrentPosition, followSpline.TargetDistance, out float progression);
                followSpline.UpdateProgression(progression);
                movement.SetGoal(goal);
            }
        }

        // Nearest point of the path from the position (= progression), then the point 'distance' meters further along it
        private static Vector3 Evaluate(SplineContainer path, Vector3 position, float distance, out float progression)
        {
            var spline = path.Spline;
            var localPosition = path.transform.InverseTransformPoint(position);
            SplineUtility.GetNearestPoint(spline, (float3)localPosition, out float3 _, out progression);
            spline.GetPointAtLinearDistance(progression, distance, out float targetProgression);
            return path.EvaluatePosition(spline, targetProgression);
        }
    }
}
