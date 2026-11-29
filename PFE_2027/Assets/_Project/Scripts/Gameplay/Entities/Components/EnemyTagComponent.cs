using PFE.Core.ECS;
using PFE.Core.NPCs.Enemy;
using PFE.Core.NPCs;



namespace PFE.Gameplay.Entities
{
    public struct EnemyTagComponent : IEntityComponent
    {
        public readonly EnemyData data;
        public EnemyTagComponent(NpcData data)
        {
            if (data is EnemyData enemyData)
                this.data = enemyData;

            this.data = null;
        }
    }
}