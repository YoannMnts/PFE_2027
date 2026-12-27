using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.ConnectAnimations;
using PFE.Gameplay.ConnectAnimations;
using PFE.Core.Fight.Charges;
using PFE.Core.Fight.Dashes;
using PFE.Core.GameControllers;
using PFE.Gameplay.BulletTimes;
using PFE.Gameplay.Npcs.Enemies;
using PFE.Utilities.Timers;

namespace PFE.Gameplay.Players.Default
{
    public partial class RuntimeDefaultPlayer
    {
        private Timer dashCooldown;
        private int currentCharge;
        private int currentCombo;
        public bool IsDashing => animationRunner != null && animationRunner.Current is DashData;

        // A charge level is playing (its ChargeUp flags lead from one level to the next)
        private bool IsCharging => animationRunner != null && animationRunner.Current is ChargeData;

        public void StartCharging()
        {
            if(currentCharge <= 0)
                return;
            
            if (animationRunner == null || IsCharging || !CanStartDash())
                return;

            EndCombo();

            // The first charge level: the dash itself only comes out on release
            if (Player.Data.DefaultDashCharge != null)
                animationRunner.Play(Player.Data.DefaultDashCharge);
        }

        public void Dash()
        {
            if(currentCharge <= 0)
                return;
            
            // Releasing the input ends the charge: what its current level announces comes out
            if (animationRunner == null || animationRunner.Current is not ChargeData level)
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
            
            bulletTimePhase?.SetResult(true);
            
            if (characterMotor == null || !characterMotor.IsGrounded)
                return;
            
            animationRunner.Play(dash);
            dashCooldown.Run();
            currentCharge--;
        }

        private void OnCooldownFinished()
        {
            if(currentCharge >= Player.Data.MaxDashSequency)
                return;
            
            currentCharge++;
            dashCooldown.Run();
        }

        private bool CanStartDash() => !IsDashing && currentCharge > 0
            && characterMotor != null && characterMotor.IsGrounded;

        private void OnDashHit(in HitboxHit hit)
        {
            if (hit.target is not RuntimeEnemy npc)
                return;

            KnockbackRequest request = PushBackExtension.FromHit(mesh.transform.position, hit, mesh.forward, chain: new[] { Address });
            npc.PushBackWithDamage(hit.hitbox.Damage, request);

            if (currentCharge <= 0)
            {
                EndCombo();
                return;
            }
            
            // The dash that hit chains once: after the first target, the charge level is already playing
            if (animationRunner.Current is not DashData hitDash || hitDash.ChargeOnHit == null)
                return;

            bulletTimePhase = new BulletTimePhase();
            currentCombo++;
            bulletTimePhase.RunAndForget();
            
            animationRunner.Play(hitDash.ChargeOnHit);
        }

        public void EndCombo()
        {
            currentCharge += currentCombo;
            currentCombo = 0;
        }
    }
}
