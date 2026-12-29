using UnityEngine;

namespace PFE.Gameplay.Players.Default
{
    // Input buffer of the attack: a request made a little too early stays valid until the body can play it
    public partial class DefaultPlayer
    {
        private float attackRequestTime = float.NegativeInfinity;

        public bool HasAttackRequest => Time.time - attackRequestTime <= Data.AttackInputBuffer;

        public void RequestAttack() => attackRequestTime = Time.time;
        public void ConsumeAttackRequest() => attackRequestTime = float.NegativeInfinity;
    }
}
