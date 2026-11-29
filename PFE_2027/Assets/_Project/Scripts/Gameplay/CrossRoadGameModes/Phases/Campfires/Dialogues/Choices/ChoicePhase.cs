using System.Threading;
using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.Dialogues;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Dialogues.Choices
{
    public class ChoicePhase : PhaseCompletionSource<ChoiceData>
    {
        private readonly CrossRoadGameModeContext gameModeContext;
        public ChoiceData[] ChoiceDatas {get ; private set;}

        public ChoicePhase(CrossRoadGameModeContext  gameModeContext, ChoiceData[] choiceDatas)
        {
            this.gameModeContext = gameModeContext;
            ChoiceDatas = choiceDatas;
        }
        
        protected override Awaitable Initialize(CancellationToken token)
        {
            Debug.Log($"Choice phase is initialized");
            return base.Initialize(token);
        }
    }
}