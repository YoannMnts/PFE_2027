using CustomECS;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.Npcs;
using UnityEngine.Splines;

namespace PFE.Gameplay.Scripts.NPCs
{
    public readonly struct EntitySetupContext
    {
        public readonly CharacterManager characterManager;
        public readonly CrossRoadGameMode crossRoadGameMode;
        public readonly EntityAddress address;

        public EntitySetupContext(CrossRoadGameModeContext context, EntityAddress address)
        {
            characterManager = context.CharacterManager;
            crossRoadGameMode = context.gameMode;
            this.address = address;
        }
    }
}
