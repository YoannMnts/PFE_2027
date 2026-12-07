using UnityEngine;
using PFE.Core.ECS;

namespace PFE.Gameplay.ConnectAnimations
{
    // What the hitter sends to the target: where, how hard, and who pushed whom before. No meters here: the target
    // decides how far a hit sends it (KnockbackReceiverComponent.distancePerStrength).
    public readonly struct KnockbackRequest
    {
        public const float MIN_DIRECTION_SQR = 0.0001f;

        public readonly Vector3 direction;      // Flat and normalized (zero when invalid)
        public readonly float strength;         // 1 = standard hit, multiplies the target's distance per strength
        public readonly Entity[] chain;         // Who pushed whom before this hit, hitter included (null = the player)

        public KnockbackRequest(Vector3 direction, float strength, Entity[] chain)
        {
            Debug.Log($"KnockbackRequest: direction: {direction}, strength: {strength}");
            direction.y = 0f;
            this.direction = direction.sqrMagnitude < MIN_DIRECTION_SQR ? Vector3.zero : direction.normalized;
            this.strength = Mathf.Max(0f, strength);
            this.chain = chain;
        }

        public bool IsValid => strength > 0f && direction != Vector3.zero;

        // Same strength and chain, new direction
        public KnockbackRequest WithDirection(Vector3 newDirection) => new(newDirection, strength, chain);
    }
}
