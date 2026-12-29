using UnityEngine;
using PFE.Core.ConnectAnimations;
using PFE.Gameplay.ConnectAnimations;
using PFE.Core.Fight.Charges;
using PFE.Core.Fight.Dashes;
using PFE.Core.GameControllers;
using PFE.Gameplay.Npcs.Enemies;

namespace PFE.Gameplay.Players.Default
{
    // Plays the dash and its charge. The Player decides if it has one left
    public partial class RuntimeDefaultPlayer
    {
        public bool IsDashing => animationRunner != null && animationRunner.Current is DashData;

        // A charge level is playing (its ChargeUp flags lead from one level to the next)
        private bool IsCharging => animationRunner != null && animationRunner.Current is ChargeData;

        public void StartCharging()
        {
            if (animationRunner == null || IsCharging || !CanStartDash())
                return;

            Player.EndCombo();

            // The first charge level: the dash itself only comes out on release
            if (Player.Data.DefaultDashCharge != null)
                animationRunner.Play(Player.Data.DefaultDashCharge);
        }

        public void Dash()
        {
            // Releasing the input ends the charge: what its current level announces comes out
            if (animationRunner == null || animationRunner.Current is not ChargeData level || !Player.CanDash)
                return;

            animationRunner.End();

            AnimationData released = level.Release;
            if (released == null)
                return;

            if (released is not DashData dash)
            {
                Debug.LogWarning($"[Runtime player Dash] Charge release '{released.name}' is not a DashData: no dash.", released);
                return;
            }
            
            Player.EndBulletTime(true);
            
            if (characterMotor == null || !characterMotor.IsGrounded)
                return;
            
            animationRunner.Play(dash);
            Player.ConsumeDash();
        }

        private bool CanStartDash() => !IsDashing && Player.CanDash
            && characterMotor != null && characterMotor.IsGrounded;

        private void OnDashHit(in HitboxHit hit)
        {
            if (hit.target is not RuntimeEnemy npc)
                return;

            KnockbackRequest request = PushBackExtension.FromHit(mesh.transform.position, hit, mesh.forward, chain: new[] { Address });
            npc.PushBackWithDamage(hit.hitbox.Damage, request);

            if (!Player.CanDash)
            {
                Player.EndCombo();
                return;
            }
            
            // The dash that hit chains once: after the first target, the charge level is already playing
            if (animationRunner.Current is not DashData hitDash || hitDash.ChargeOnHit == null)
                return;

            Player.ChainDash();
            animationRunner.Play(hitDash.ChargeOnHit);
        }
    }
}
