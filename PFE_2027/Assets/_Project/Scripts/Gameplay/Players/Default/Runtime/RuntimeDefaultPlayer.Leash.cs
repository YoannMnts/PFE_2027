using TraversalPro;
using UnityEngine;
using PFE.Gameplay.Entities;

namespace PFE.Gameplay.Players.Default
{
    public partial class RuntimeDefaultPlayer
    {
        // Beyond radius + this margin, the player is pulled back instead of only being blocked
        private const float LEASH_OUTSIDE_MARGIN = 0.1f;

        // Applies the leash placed by LeashSystem, every physics step. At the edge, the outward part of the
        // velocity goal is removed so the player slides along the circle instead of leaving it.
        private void ApplyPilgrimLeash(ICharacterMotor motor)
        {
            // No puppet (between two areas) or no pilgrim: free movement
            if (!Address.TryGetComponent<LeashComponent>(out var leash) || !leash.IsActive)
                return;

            Vector3 fromCenter = motor.Rigidbody.position - leash.Center;
            fromCenter.y = 0f;

            float distance = fromCenter.magnitude;
            if (distance < leash.radius)
                return;

            Vector3 outward = fromCenter / distance;
            Vector3 goal = motor.LocalVelocityGoal;

            float outwardSpeed = Vector3.Dot(goal, outward);
            if (outwardSpeed > 0f)
                goal -= outward * outwardSpeed;

            // Already outside (the pilgrim walked away): pull the player back towards the circle
            if (distance > leash.radius + LEASH_OUTSIDE_MARGIN)
                goal -= outward * leash.pullBackSpeed;

            motor.LocalVelocityGoal = goal;
        }
    }
}
