using System;
using System.Threading;
using Helteix.ChanneledProperties;
using Helteix.ChanneledProperties.Priorities;
using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.Area;
using PFE.Core.Dialogues;
using PFE.Gameplay.CrossRoadGameModes.Phases.Generations;
using PFE.Gameplay.Areas;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Dialogues.Choices;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Dialogues.Talks;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Dialogues
{
    public class DialoguePhase : Phase<bool>
    {
        private readonly CrossRoadGameModeContext gameModeContext;
        private IRuntimeArea runtimeArea;
        private readonly AreaData currentArea;
        private readonly TalkData talkData;
        
        private ChannelKey key;
        private TempAreaContext tempAreaContext;

        public DialoguePhase(CrossRoadGameModeContext gameModeContext, DialogueAreaData currentArea)
        {
            this.gameModeContext = gameModeContext;
            this.currentArea = currentArea;
            talkData = currentArea.TalkData;
        }
        
        protected override Awaitable Initialize(CancellationToken token)
        {
            key = ChannelKey.GetUniqueChannelKey();
            foreach (var player in gameModeContext.gameMode.Players)
            {
                player.ShowUI.AddPriority(key, PriorityTags.High, true);
            }
            
            return base.Initialize(token);
        }
        
        protected override async Awaitable<bool> Execute(CancellationToken token)
        {
            var generateAreaPhase = new GenerateTempArea(currentArea);
            var areaResult = await generateAreaPhase.Run();

            tempAreaContext = areaResult.value;
            
            var generateInteractablePhase = new GenerateInteractablePhase(gameModeContext);
            generateInteractablePhase.RunAndForget();

            var generateNpcPhase = new GenerateCharacterPhase(gameModeContext, currentArea, tempAreaContext.runtimeArea, isTemporary: true);
            await generateNpcPhase.Run();

            var currentTalkData = talkData;
            
            while (true)
            {
                var talkPhase =  new TalkPhase(gameModeContext, currentTalkData.Texts);
                PhaseResult<bool> talkResult = await talkPhase.Run();

                //---Douane de check si pas atteint la fin---//
                if (!talkResult.value)
                    return false;
                
                //---Douane de check si plus de choice---//
                if (currentTalkData.Choices.Length == 0)
                    break;

                var choicePhase = new ChoicePhase(gameModeContext, currentTalkData.Choices);
                PhaseResult<ChoiceData> choiceResult = await choicePhase.Run();
                currentTalkData = choiceResult.value.NextTalk;
            }

            return true;
        }
        
        protected override Awaitable Dispose(CancellationToken token)
        {
            foreach (var player in gameModeContext.gameMode.Players)
            {
                player.ShowUI.RemovePriority(key);
            }
            
            tempAreaContext.Release();
            
            return base.Dispose(token);
        }
    }
}