using CustomECS;
using PFE.Gameplay.Scripts.Components;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace PFE.Gameplay.Entities
{
    [UpdateSystem]
    public struct FollowSplineSystem : ISystem
    {
        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            var world = worldState.world;
            var query = EntityQuery.Base
                .WithAll<FollowSplineComponent>()
                .WithAll<AIMovementComponent>()
                .WithAll<PositionComponent>();
            
            foreach (var address in world.Query(query))
            {
                if (!address.TryGetComponentRef<FollowSplineComponent>(out var followSplineRef))
                    continue;
                
                if(!address.TryGetComponentRef<AIMovementComponent>(out var movementRef))
                    continue;
                
                if(!address.TryGetComponentRef<PositionComponent>(out var positionRef))
                    continue;

                ref var followSpline = ref followSplineRef.GetValue();
                ref var movement = ref movementRef.GetValue();
                ref var position = ref positionRef.GetValue();

                if (!followSpline.TryGetSplineContainer(out var splineContainer))
                    continue;

                var goal = Evaluate(splineContainer, position.CurrentPosition, followSpline.TargetDistance, out float progression);
                followSpline.UpdateProgression(progression);
                movement.SetGoal(goal);
            }
        }

        // Nearest point of the path from the position (= progression), then the point 'distance' meters further along it
        private static Vector3 Evaluate(SplineContainer path, Vector3 position, float distance, out float progression)
        {
            var spline = path.Spline;
            var localPosition = path.transform.InverseTransformPoint(position);
            SplineUtility.GetNearestPoint(spline, localPosition, out float3 _, out progression);
            spline.GetPointAtLinearDistance(progression, distance, out float targetProgression);
            return path.EvaluatePosition(spline, targetProgression);
        }
    }
}
