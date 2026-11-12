using PFE.Gameplay.Npcs.Enemies;


namespace PFE.Gameplay.CrossRoadGameModes.Phases.Battles
{
    public struct BattleContext
    {
        public readonly BattlePhase phase;

        public BattleContext(BattlePhase phase)
        {
            this.phase = phase;
        }
    }
}