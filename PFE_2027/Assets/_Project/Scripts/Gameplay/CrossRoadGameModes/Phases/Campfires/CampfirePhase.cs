using System.Collections.Generic;
using System.Threading;
using Helteix.ChanneledProperties;
using Helteix.ChanneledProperties.Priorities;
using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.Area;
using PFE.Gameplay.Players;
using PFE.Gameplay.CrossRoadGameModes.Phases.Generations;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Campfires
{
    public class CampfirePhase : Phase<bool>
    { 
        private readonly CrossRoadGameModeContext gameModeContext;
        private ChannelKey playerKey;
        public IEnumerable<IPlayer> Players => gameModeContext.gameMode.Players;
        
        private readonly CampfireAreaData currentArea;
        
        
        public CampfirePhase(CrossRoadGameModeContext gameModeContext, CampfireAreaData currentArea)
        {
            this.currentArea = currentArea;
            this.gameModeContext = gameModeContext;
        }
        
        //-----------------------------------------

        protected override Awaitable Initialize(CancellationToken token)
        {
            playerKey = ChannelKey.GetUniqueChannelKey();
            foreach (var player in Players)
            {
                player.ShowUI.AddPriority(playerKey, PriorityTags.Default, false);
            }
            return base.Initialize(token);
        }
        
        
        protected override async Awaitable<bool> Execute(CancellationToken token)
        {
            var cleanupPhase = new CleanupPhase(gameModeContext);
            await cleanupPhase.Run();
            
            var generateCampfireAreaPhase = new GenerateAreaPhase(gameModeContext, currentArea);
            var campfireResult = await generateCampfireAreaPhase.Run();
            
            var runtimeArea = campfireResult.value;

            var generateNpcPhase = new GenerateNpcPhase(gameModeContext, currentArea, runtimeArea);
            await generateNpcPhase.Run();
            
            var campPhase = new CampPhase(gameModeContext, runtimeArea, currentArea.DialogueAreaData);
            var campResult = await campPhase.Run();
            
            return campResult.value;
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