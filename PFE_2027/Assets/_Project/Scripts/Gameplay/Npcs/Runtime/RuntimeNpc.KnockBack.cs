using CustomECS;
using UnityEngine;
using PFE.Gameplay.ConnectAnimations;
using PFE.Gameplay.Entities;

namespace PFE.Gameplay.Npcs
{
    // Runtime side of the knockback. The slide itself lives in KnockbackComponent and advances in KnockbackSystem:
    // this part turns a received request into that component, then moves the NavMeshAgent by what the system computed.
    public abstract partial class RuntimeNpc
    {
        public bool IsKnockedBack => Address.HasComponent<KnockbackComponent>();

        // Strength of this NPC's hits: 1 normally (the hitbox decides alone), what is left of its slide while knocked back
        protected float StrengthScale => Address.TryGetComponent(out KnockbackComponent knockback)
            ? knockback.RemainingStrength
            : 1f;

        // Direction used when this NPC and its target overlap: where it slides, or where it faces
        protected Vector3 HitFallbackDirection => Address.TryGetComponent(out KnockbackComponent knockback)
            ? knockback.direction
            : (Mesh != null ? Mesh : transform).forward;

        // An NPC can't push one that already pushed it, directly or through others (no loop A -> B -> C -> B)
        protected bool WasPushedBy(IRuntimeNpc npc)
            => npc is IRuntimeCharacterEntity other
               && Address.TryGetComponent(out KnockbackComponent knockback)
               && knockback.ChainContains(other.Address.entity);

        // Chain sent with this NPC's hits: its own chain + itself (just itself when it isn't sliding)
        private Entity[] ChainForMyHits()
            => Address.TryGetComponent(out KnockbackComponent knockback)
                ? knockback.ChainFor(Address.entity)
                : new[] { Address.entity };

        public virtual void ApplyKnockback(in KnockbackRequest request)
        {
            if (NavMeshAgent == null || !NavMeshAgent.isOnNavMesh)
                return;

            // No receiver = this NPC can't be pushed (no PushbackData)
            if (!Address.TryGetComponent(out KnockbackReceiverComponent receiver))
                return;

            var pushback = receiver.data;
            Vector3 direction = pushback.Redirect != null
                ? KnockbackRedirect.Redirect(Address.world, Address.entity, transform.position, request.direction, pushback.Redirect)
                : request.direction;

            // The whole computation: what the hitter sends * how far this NPC goes for a strength of 1
            float distance = request.strength * receiver.distancePerStrength.Value;
            var knockback = new KnockbackComponent(pushback.ProgressOverTime, direction, distance, request.strength, request.chain);
            if (!request.IsValid || distance <= 0f || knockback.duration <= 0f)
                return;

            // A new hit replaces the current slide (overwriting an existing component moves nothing)
            Address.AddComponent(knockback);

            // Replaces the current attack; its animation lasts as long as the curve (PlayDuration),
            // a new hit restarts both
            AnimationRunner?.Begin(pushback);

            NavMeshAgent.ResetPath();
            NavMeshAgent.velocity = Vector3.zero;
        }

        // Moves the agent by what KnockbackSystem accumulated (LateUpdate: after the Update group)
        private void ApplyKnockbackDisplacement()
        {
            if (!Address.TryGetComponentRef<KnockbackComponent>(out var knockbackRef))
                return;

            if (NavMeshAgent == null || !NavMeshAgent.isOnNavMesh)
            {
                Address.RemoveComponent<KnockbackComponent>();   // outside any query: direct is fine
                return;
            }

            // Through the ref: the reset of the pending displacement must reach the store
            NavMeshAgent.Move(knockbackRef.GetValue().ConsumeDisplacement());
        }
    }
}
