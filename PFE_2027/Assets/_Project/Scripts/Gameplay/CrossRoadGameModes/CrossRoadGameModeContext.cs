using PFE.Gameplay.Npcs;


namespace PFE.Gameplay.CrossRoadGameModes
{
    public struct CrossRoadGameModeContext
    {
        //Npc manager rempli du lancement du gamemode 
        public CharacterManager CharacterManager => gameMode.CharacterManager;
        
        //Sound manager rempli du lancement du gamemode 
        public readonly CrossRoadGameMode gameMode;
        
        public CrossRoadGameModeContext(CrossRoadGameMode gameMode)
        {
            //associe le context à son gamemode
            this.gameMode = gameMode;
        }
    }
}