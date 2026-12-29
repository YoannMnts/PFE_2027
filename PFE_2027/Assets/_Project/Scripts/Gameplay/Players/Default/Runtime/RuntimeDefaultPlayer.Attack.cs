using AnimationConnector;
using Sirenix.OdinInspector;
using UnityEngine;
using PFE.Core.ConnectAnimations;
using PFE.Core.Fight;
using PFE.Core.Fight.Dashes;
using PFE.Gameplay.ConnectAnimations;
using PFE.Gameplay.Npcs;

namespace PFE.Gameplay.Players.Default
{
    // Plays the attacks the Player asks for, when the current action allows it
    public partial class RuntimeDefaultPlayer
    {
        [SerializeField, BoxGroup("Attack", true, false, -1f)] 
        private HitboxAnchors hitboxAnchors;

        [SerializeField, BoxGroup("Attack")]
        private LayerMask hitMask;

        private AnimationRunner animationRunner;
        
        public void PlayAttack()
        {
            Player.RequestAttack();
            TryConsumeAttackRequest();
        }

        // Also called every LateUpdate: a buffered request comes out as soon as it can
        private void TryConsumeAttackRequest()
        {
            if (!Player.HasAttackRequest)
                return;

            Player.EndBulletTime(false);

            // Kept buffered until the combo window opens or the request expires
            if (!TryGetNextAttack(out AttackData attack))
                return;

            animationRunner.Play(attack);
            Player.ConsumeAttackRequest();
        }

        // The basic attack when nothing plays, the next one of the combo while its window is open
        private bool TryGetNextAttack(out AttackData attack)
        {
            if (!animationRunner.IsRunning)
                attack = Player.Data.BasicAttack;
            else
                attack = animationRunner.TryGetFlag<Combo>(out var combo) ? combo.NextAttack : null;

            return attack != null;
        }

        // Every hit of the player's actions (HitboxHandler.OnHit): the dash has its own reaction, the rest hits
        // like an attack
        private void OnHit(in HitboxHit hit)
        {
            if (hit.action is DashData)
                OnDashHit(in hit);
            else
                OnAttackHit(in hit);
        }

        // What the player's attacks do to what they touch: pushed away from the player, base strength
        private void OnAttackHit(in HitboxHit hit)
        {
            if (hit.target is not IRuntimeNpc npc)
                return;
            
            KnockbackRequest request = PushBackExtension.FromHit(mesh.transform.position, hit, mesh.forward, chain: new[] { Address });
            npc.PushBackWithDamage(hit.hitbox.Damage, request);
        }
    }
}