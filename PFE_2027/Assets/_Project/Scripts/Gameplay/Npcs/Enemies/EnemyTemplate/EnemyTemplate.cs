using CustomECS;
using PFE.Core.Characters.Enemy;
using PFE.Gameplay.Entities;

namespace PFE.Gameplay.Npcs.Enemies
{
    public partial class EnemyTemplate : Enemy<EnemyTemplateData>
    {
        protected override void AddSpecificComponent(EnemyTemplateData data, EntityAddress address)
        {
            base.AddSpecificComponent(data, address);
            
            address.AddComponent(new AIMovementComponent());
        }
    }
}
