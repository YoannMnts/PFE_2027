using System.Collections.Generic;
using System.Threading;
using Helteix.ChanneledProperties;
using Helteix.ChanneledProperties.Priorities;
using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.Area;
using PFE.Core.NPCs.Pilgrims;
using PFE.Gameplay.Npcs;
using PFE.Gameplay.Npcs.Pilgrims;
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
        
        
        public CampfirePhase(CrossRoadGameModeContext gameModeContext, CampfireAreaData currentArea) : this(gameModeContext)
        {
            this.currentArea = currentArea;
        }

        private CampfirePhase(CrossRoadGameModeContext gameModeContext)
        {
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
            //TODO mettre le clean up => generate dans initialize 
            var cleanupPhase = new CleanupPhase(gameModeContext);
            await cleanupPhase.Run();
            
            //generate campfire zone
            var generateCampfireAreaPhase = new GenerateAreaPhase(gameModeContext, currentArea);
            var campfireResult = await generateCampfireAreaPhase.Run();
            
            //generate pilgrim
            var generateNpcPhase = new GenerateNpcPhase(gameModeContext, currentArea, campfireResult.value);
            await generateNpcPhase.Run();
            
            if (!gameModeContext.NpcManager.TryGetFirstData(out PilgrimData pilgrimData))
            {
                return false;
            }
            
            bool result = false;

            if (gameModeContext.NpcManager.TryGetInstance(pilgrimData, out INpcInstance npcInstance)
                && npcInstance is PilgrimInstance pilgrimInstance)
            {
                
                //TODO TOUT CHANGER => la camp ne doit pas attendre la phase de dialogue
                //campPhase se termine quand la dialogue est lancée (car dialogue = area + npc propre)
                var campPhase = new CampPhase(gameModeContext, campfireResult.value, currentArea.DialogueAreaData);
                var dialogueResult = await campPhase.Run();

                if (dialogueResult.value == null)
                {
                    result = true;
                    return false;
                }

                var isDialogueFinish = await dialogueResult.value.Run();
                result = isDialogueFinish.value;

            }
            return result;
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