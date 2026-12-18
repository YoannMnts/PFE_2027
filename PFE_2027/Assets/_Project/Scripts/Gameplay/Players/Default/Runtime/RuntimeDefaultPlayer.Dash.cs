using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.ConnectAnimations;
using PFE.Gameplay.ConnectAnimations;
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

        public void StartCharging()
        {
            if(currentCharge <= 0)
                return;
            
            if (animationRunner == null || animationRunner.IsCharging || !CanStartDash())
                return;

            EndCombo();
            animationRunner.BeginCharge(Player.Data.DefaultDash);
        }

        public void Dash()
        {
            if(currentCharge <= 0)
                return;
            
            if (animationRunner == null || !animationRunner.TryReleaseCharge(out AnimationData released) || released == null)
                return;

            if (released is not DashData dash)
            {
                Debug.LogWarning($"[Runtime player Dash] Charge release '{released.name}' is not a DashData: no dash.", released);
                return;
            }
            
            bulletTimePhase?.SetResult(true);
            
            if (characterMotor == null || !characterMotor.IsGrounded)
                return;
            
            animationRunner.Begin(dash, OnDashHit);
            dashCooldown.Run();
            currentCharge--;
        }

        private void OnCooldownFinished()
        {
            if(currentCharge >= Player.Data.DefaultDash.MaxCharge)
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
            
            AnimationData currentData = animationRunner.Current;
            if (currentData == null || !currentData.TryGetFlag(out ChargeOnHit chargeOnHit) || chargeOnHit.Charge == null)
                return;

            bulletTimePhase = new BulletTimePhase();
            currentCombo++;
            bulletTimePhase.RunAndForget();
            
            animationRunner.BeginChargeAt(chargeOnHit.Charge);
        }

        public void EndCombo()
        {
            currentCharge += currentCombo;
            currentCombo = 0;
        }
    }
}
