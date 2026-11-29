using Helteix.Tools.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PFE.Core.Dialogues;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Dialogues.Choices
{
    public class ChoiceUIItem :  UIItem<ChoiceData>
    {
        [SerializeField] private Button choiceButton;
        [SerializeField] private TMP_Text choiceText;
        
        private ChoiceData currentChoice;
        private ChoicePhaseUI choicePhaseUI;

        private void Awake()
        {
            choicePhaseUI = GetComponentInParent<ChoicePhaseUI>();
        }

        protected override void SyncUI(ChoiceData current)
        {
            if(currentChoice != null)
                return;
            
            currentChoice = current;
            choiceButton.onClick.AddListener(ChooseTalk);
            choiceText.text = current.Text;
        }

        private void ChooseTalk()
        {
            choicePhaseUI.ChooseTalk(currentChoice);
        }

        protected override void ClearUI()
        {
        }
    }
}