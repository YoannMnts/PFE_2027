

using AnimationConnector;
using PFE.Core.Characters.Players;
using Sirenix.OdinInspector;
using UnityEngine;
using PFE.Core.ConnectAnimations;
using PFE.Core.Fight;
using PFE.Core.Fight.Dashes;
using PFE.Core.GameControllers;
using PFE.Gameplay.ConnectAnimations;
using PFE.Gameplay.BulletTimes;
using PFE.Gameplay.Npcs;

namespace PFE.Gameplay.Players.Default
{
    public partial class RuntimeDefaultPlayer
    {
        [SerializeField, BoxGroup("Attack", true, false, -1f)] 
        private HitboxAnchors hitboxAnchors;

        [SerializeField, BoxGroup("Attack")]
        private LayerMask hitMask;

        private AnimationRunner animationRunner;
        
        private float attackRequestTime = float.NegativeInfinity;
        
        public void PlayAttack()
        {
            attackRequestTime = Time.time;
            TryConsumeAttackRequest();
        }

        private void TryConsumeAttackRequest()
        {
            // Moveset and input buffer come from the character data
            PlayerData data = Player?.Data;
            if (data == null || data.BasicAttack == null)
                return;

            if (Time.time - attackRequestTime > data.AttackInputBuffer)
                return;

            bulletTimePhase?.SetResult(false);
            
            AttackData attack;
            if (!animationRunner.IsRunning)
                attack = data.BasicAttack;
            
            else if (animationRunner.TryGetFlag<Combo>(out var combo) 
                     && combo.NextAttack != null)
                attack = combo.NextAttack;
            
            else
                return; // Keep the request buffered until the combo window opens or it expires
            
            animationRunner.Play(attack);
            attackRequestTime = float.NegativeInfinity;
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