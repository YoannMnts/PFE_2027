using PFE.Core.ECS;

namespace PFE.Gameplay.Scripts.Components
{
    public struct PendingNpcComponent : IEntityComponent
    {
        public readonly float progressionGoal;
        public bool IsGoalReached { get; private set; }

        public PendingNpcComponent(float progressionGoal)
        {
            IsGoalReached = false;
            this.progressionGoal = progressionGoal;
        }

        public void Tick(float pilgrimProgress)
        {
            IsGoalReached = progressionGoal <= pilgrimProgress;
        }
    }
}