using Helteix.Tools.Phases;
using Helteix.Tools.Phases.Listeners;
using UnityEngine;
using PFE.Utilities;

namespace PFE.Gameplay.BulletTimes
{
    public class BulletTimePhaseUI : MonoPhaseListener<BulletTimePhase>
    {
        [SerializeField] private CanvasGroup group;
        
        private BulletTimePhase currentPhase;

        
        private void Awake()
        {
            group.Hide();
        }

        protected override void OnPhaseBegin(BulletTimePhase phase)
        {
            base.OnPhaseBegin(phase);

            if (currentPhase != null)
            {
                currentPhase.Cancel();
            }
            currentPhase = phase;
            
            group.Show();
        }

        protected override void OnPhaseEnd(BulletTimePhase phase)
        {
            base.OnPhaseEnd(phase);
            
            group.Hide();
            currentPhase = null;
        }
    }
}