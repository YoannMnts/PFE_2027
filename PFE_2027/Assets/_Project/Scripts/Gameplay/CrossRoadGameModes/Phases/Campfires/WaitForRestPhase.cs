using System.Collections.Generic;
using System.Threading;
using Helteix.ChanneledProperties;
using Helteix.ChanneledProperties.Priorities;
using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.Area;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Dialogues;
using PFE.Gameplay.Players;
using PFE.Gameplay.Areas;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Campfires
{
    public class WaitForRestPhase : PhaseCompletionSource<bool>
    {
        private readonly CrossRoadGameModeContext gameModeContext;
        private ChannelKey playerKey;
        public IEnumerable<IPlayer> Players => gameModeContext.gameMode.Players;
        private readonly IRuntimeArea currentArea;
        public readonly DialogueAreaData dialogueArea;

        public WaitForRestPhase(CrossRoadGameModeContext gameModeContext, IRuntimeArea currentArea,  DialogueAreaData dialogueArea)
        {
            this.gameModeContext = gameModeContext;
            this.currentArea = currentArea;
            this.dialogueArea = dialogueArea;
        }

        protected override Awaitable Initialize(CancellationToken token)
        {
            playerKey = ChannelKey.GetUniqueChannelKey();
            foreach (var player in Players)
            {
                player.ShowUI.AddPriority(playerKey, PriorityTags.Default, false);
            }
            
            return base.Initialize(token);
        }
        
        protected override Awaitable Dispose(CancellationToken token)
        {
            foreach (var player in Players)
            {
                player.ShowUI.RemovePriority(playerKey);
            }
            return base.Dispose(token);
        }
    }
}