using PFE.Core.ECS;
using PFE.Core.ECS.Attributes;

namespace PFE.Gameplay.Scripts.Components
{
    public struct PendingNpcComponent : IEntityComponent
    {
        public readonly float progressionGoal;

        public PendingNpcComponent(float progressionGoal)
        {
            this.progressionGoal = progressionGoal;
        }
    }
}