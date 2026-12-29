using Helteix.Tools.Phases;
using PFE.Gameplay.BulletTimes;
using PFE.Utilities.Timers;
using UnityEngine;

namespace PFE.Gameplay.Players.Default
{
    // Dash charges, their cooldown, and the bullet time of a dash that hit
    public partial class DefaultPlayer
    {
        private readonly Timer dashCooldown;
        private int currentCharge;
        private int currentCombo;
        private BulletTimePhase bulletTimePhase;

        public bool CanDash => currentCharge > 0;

        public void ConsumeDash()
        {
            currentCharge--;
            dashCooldown.Run();
        }

        // The dash hit and goes on with another charge, in bullet time
        public void ChainDash()
        {
            currentCombo++;
            bulletTimePhase = new BulletTimePhase();
            bulletTimePhase.RunAndForget();
        }

        // Gives back the charges of the dashes that hit
        public void EndCombo()
        {
            currentCharge = Mathf.Min(currentCharge + currentCombo, Data.MaxDashSequency);
            currentCombo = 0;
        }

        public void EndBulletTime(bool hasDashed)
        {
            bulletTimePhase?.SetResult(hasDashed);
            bulletTimePhase = null;
        }

        private void OnCooldownFinished()
        {
            if (currentCharge >= Data.MaxDashSequency)
                return;

            currentCharge++;
            dashCooldown.Run();
        }
    }
}
