using System.Collections.Generic;
using AnimationConnector;
using UnityEngine;
using PFE.Core.ConnectAnimations;

namespace PFE.Gameplay.ConnectAnimations.Handlers
{
    // The Hitbox flags of one runner: every tick inside their window, finds what they touch and hands each new
    // target to OnHit, once per play of an action. Its owner tells it where to look (Setup) and plugs OnHit.
    public sealed class HitboxHandler : IFlagHandler<Hitbox>
    {
        private const int MAX_COLLIDERS = 16;

        private readonly Collider[] overlapResults = new Collider[MAX_COLLIDERS];
        // Hits of one query, handed to OnHit once the detection is over
        private readonly HitboxHit[] hitBuffer = new HitboxHit[MAX_COLLIDERS];
        private readonly List<IDamageable> alreadyHit = new(MAX_COLLIDERS);

        private HitboxAnchors anchors;
        private IDamageable self;           // The owner itself, never hit by its own actions (can be null)
        private LayerMask hitMask;

        private int currentPlayID = -1;
        private int warnedPlayID = -1;
        private bool isDispatching;

        // Once per target and per play of an action (hit.action: the action that hit)
        public event HitboxHitHandler OnHit;

        // Where the hitboxes are (bones), who they never hit (the owner itself), what they can touch
        public void Setup(HitboxAnchors anchors, IDamageable self, LayerMask hitMask)
        {
            this.anchors = anchors;
            this.self = self;
            this.hitMask = hitMask;
        }

        // A window shorter than a tick is crossed without any OnTick: it is checked once when entered
        public void OnEnter(Hitbox flag, in FlagContext context)
        {
            if (!flag.Window.IsContains(context.time))
                Query(flag, in context);
        }

        public void OnTick(Hitbox flag, in FlagContext context) => Query(flag, in context);

        private void Query(Hitbox hitbox, in FlagContext context)
        {
            // Called from a hit of this very query (its callback started another action): the new action's hitboxes
            // are checked on the next tick, the buffer is still being handed out
            if (isDispatching)
                return;

            // A new play: every target can be hit again. The loops of the same play keep the targets already hit
            if (context.playID != currentPlayID)
            {
                alreadyHit.Clear();
                currentPlayID = context.playID;
            }

            if (!TryGetAnchor(hitbox, context.playID, out Transform anchor))
                return;

            HitboxMath.GetPose(anchor, hitbox, out Vector3 center, out Quaternion rotation);

            int count = hitbox.Shape switch
            {
                HitboxShape.Box => Physics.OverlapBoxNonAlloc(center, hitbox.Size * 0.5f, overlapResults, rotation, hitMask, QueryTriggerInteraction.Collide),
                HitboxShape.Sphere => Physics.OverlapSphereNonAlloc(center, hitbox.Size.x, overlapResults, hitMask, QueryTriggerInteraction.Collide),
                HitboxShape.Capsule => OverlapCapsule(center, rotation, hitbox.Size),
                _ => 0,
            };

            // Detection first, callbacks after: a callback may start another action (e.g. a dash chain), every target
            // of this hitbox still reaches OnHit with the action that hit it
            IAnimationData action = context.runner.Current;
            int hitCount = 0;
            for (int i = 0; i < count; i++)
            {
                Collider collider = overlapResults[i];
                IDamageable target = collider.GetComponentInParent<IDamageable>();
                if (target == null || ReferenceEquals(target, self) || alreadyHit.Contains(target))
                    continue;

                alreadyHit.Add(target);
                hitBuffer[hitCount++] = new HitboxHit(target, collider, hitbox, center, action);
            }

            HitboxHitHandler onHit = OnHit;
            isDispatching = true;
            for (int i = 0; i < hitCount; i++)
                onHit?.Invoke(in hitBuffer[i]);
            isDispatching = false;
        }

        private bool TryGetAnchor(Hitbox hitbox, int playID, out Transform anchor)
        {
            if (anchors != null && anchors.TryGet(hitbox.Anchor, out anchor) && anchor != null)
                return true;

            // Once per play: the window stays open for several ticks
            if (warnedPlayID != playID)
            {
                warnedPlayID = playID;
                Debug.LogError($"[HitboxHandler] No bone for anchor '{(hitbox.Anchor != null ? hitbox.Anchor.name : "none")}' on '{(anchors != null ? anchors.name : "no HitboxAnchors, Setup not called")}'.", anchors);
            }

            anchor = null;
            return false;
        }

        private int OverlapCapsule(Vector3 center, Quaternion rotation, Vector3 size)
        {
            HitboxMath.GetCapsule(center, rotation, size,
                out Vector3 point0, out Vector3 point1, out var radius);

            return Physics.OverlapCapsuleNonAlloc
                (point0, point1, radius, overlapResults, hitMask, QueryTriggerInteraction.Collide);
        }
    }
}
