using System;
using CustomECS;
using PFE.Core.Curves;
using UnityEngine;

namespace PFE.Gameplay.Entities
{
    // An ongoing slide: present = knocked back. Removed by KnockbackSystem once over.
    public struct KnockbackComponent : IEntityComponent
    {
        public readonly AnimationCurve curve;    // PushbackData.ProgressOverTime
        public readonly Vector3 direction;       // Flat, normalized
        public readonly float distance;          // Total meters of this slide
        public readonly float strength;          // Received, passed on (fading) to what this entity bumps into
        public readonly float duration;

        // Who pushed whom before reaching this entity, oldest first ([0] started the series).
        // Never modified once given: a new hit always builds a new array (see ChainFor)
        private readonly EntityAddress[] chain;

        public ReadOnlySpan<EntityAddress> Chain => chain;

        public float Elapsed { get; private set; }

        // Accumulated by KnockbackSystem, applied then reset by the runtime on its NavMeshAgent
        private Vector3 pendingDisplacement;

        public KnockbackComponent(AnimationCurve curve, Vector3 direction, float distance, float strength, EntityAddress[] chain)
        {
            this.curve = curve;
            this.direction = direction;
            this.distance = distance;
            this.strength = strength;
            this.chain = chain;
            duration = curve.GetProgressDuration();
            Elapsed = 0f;
            pendingDisplacement = Vector3.zero;
        }

        public bool IsFinished => Elapsed >= duration;
        public bool HasPendingDisplacement => pendingDisplacement != Vector3.zero;

        // What is left of the received strength: full right after the hit, 0 at the end of the curve
        public float RemainingStrength => strength * (1f - Mathf.Clamp01(curve.EvaluateProgress(Elapsed)));

        // True when 'entity' already pushed someone in the chain that led to this entity: it can't be pushed by it
        public bool ChainContains(EntityAddress entity)
        {
            if (chain == null)
                return false;

            for (int i = 0; i < chain.Length; i++)
            {
                if (chain[i].entity == entity.entity)
                    return true;
            }
            return false;
        }

        // Chain given to what this entity pushes: its own chain + itself.
        // Always a new array: copies of this component share the current one
        public EntityAddress[] ChainFor(EntityAddress self)
        {
            int length = chain?.Length ?? 0;
            var next = new EntityAddress[length + 1];
            if (length > 0)
                Array.Copy(chain, next, length);
            next[length] = self;
            return next;
        }

        public void Advance(float elapsed, Vector3 displacement)
        {
            Elapsed = elapsed;
            pendingDisplacement += displacement;
        }

        // The runtime takes everything accumulated since its last frame (call it through a ref)
        public Vector3 ConsumeDisplacement()
        {
            var displacement = pendingDisplacement;
            pendingDisplacement = Vector3.zero;
            return displacement;
        }
    }
}
