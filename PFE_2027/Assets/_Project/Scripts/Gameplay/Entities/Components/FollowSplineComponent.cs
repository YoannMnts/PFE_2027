using PFE.Core.ECS;
using UnityEngine.Splines;

namespace PFE.Gameplay.Scripts.Components
{
    public struct FollowSplineComponent : IEntityComponent
    {
        // How far ahead on the path the NPC aims, in meters (PilgrimData.TargetPositionDistance)
        public float TargetDistance { get; private set; }

        private SplineContainer splineContainer;

        // Normalized position on the path (0 = start, 1 = end), written by FollowSplineSystem
        public float Progression { get; private set; }

        public FollowSplineComponent(float targetDistance)
        {
            TargetDistance = targetDistance;
            splineContainer = null;
            Progression = 0;
        }

        public bool TryGetSplineContainer(out SplineContainer spline)
        {
            if (splineContainer == null)
            {
                spline = null;
                return false;
            }
            
            spline = splineContainer;
            return true;
        }
        
        public void SetPath(SplineContainer path)
        {
            splineContainer = path;
            Progression = 0;
        }

        public void UpdateProgression(float progression) => Progression = progression;
    }
}
