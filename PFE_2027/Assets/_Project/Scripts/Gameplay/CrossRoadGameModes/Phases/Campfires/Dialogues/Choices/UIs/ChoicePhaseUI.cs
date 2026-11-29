using Helteix.Tools.Phases;
using Helteix.Tools.Phases.Listeners;
using UnityEngine;
using PFE.Core.Dialogues;
using PFE.Utilities;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Dialogues.Choices
{
    public class ChoicePhaseUI : MonoPhaseListener<ChoicePhase>
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private ChoiceUIList choiceList;
        
        private ChoicePhase currentPhase;

        private void Awake()
        {
            group.Hide();
        }

        protected override void OnPhaseBegin(ChoicePhase phase)
        {
            base.OnPhaseBegin(phase);

            if(currentPhase != null)
                currentPhase.Cancel();
            
            currentPhase = phase;
            
            var choices = phase.ChoiceDatas;
            
            choiceList.Connect(choices);
            group.Show();
        }

        protected override void OnPhaseEnd(ChoicePhase phase)
        {
            base.OnPhaseEnd(phase);

            group.Hide();
            choiceList.Disconnect();
            currentPhase = null;
        }

        public void ChooseTalk(ChoiceData currentChoice)
        {
            currentPhase.SetResult(currentChoice);
        }
    }
}