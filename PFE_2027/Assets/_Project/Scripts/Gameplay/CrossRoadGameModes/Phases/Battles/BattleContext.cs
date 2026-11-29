using PFE.Gameplay.Npcs.Enemies;


namespace PFE.Gameplay.CrossRoadGameModes.Phases.Battles
{
    public struct BattleContext
    {
        public readonly BattlePhase phase;
        public readonly EnemyInstance instance;

        public BattleContext(BattlePhase phase, EnemyInstance instance)
        {
            this.phase = phase;
            this.instance = instance;
        }
    }
}