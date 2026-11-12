using System.Collections.Generic;
using Helteix.ChanneledProperties;
using Helteix.Tools.Phases;
using PFE.Gameplay.Npcs.Pilgrims;
using PFE.Gameplay.Players;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Battles
{
    public class ProtectPilgrimPhase : PhaseCompletionSource<bool>
    {
        private readonly CrossRoadGameModeContext gameModeContext;
        public IEnumerable<IPlayer> Players => gameModeContext.gameMode.Players;
        private ChannelKey interactStateKey;
        

        public ProtectPilgrimPhase(CrossRoadGameModeContext context)
        {
            this.gameModeContext = context;
        }
    }
}