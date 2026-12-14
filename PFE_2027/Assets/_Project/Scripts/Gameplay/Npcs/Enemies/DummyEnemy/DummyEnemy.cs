
using PFE.Core.Characters.Enemy;

namespace PFE.Gameplay.Npcs.Enemies
{
    // Rules of the DummyEnemy enemy (stateless, its state lives in EnemyInstance).
    // Override the Enemy<TData> defaults here: RedirectTargetPosition, ModifyHealth, Dying...
    public partial class DummyEnemy : Enemy<DummyEnemyData>
    {
        
    }
}
