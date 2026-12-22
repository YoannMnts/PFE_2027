using System;

namespace AnimationConnector
{
    public class HitboxFlagHandler : IFlagHandler<HitboxFlag>
    {
        public event Action OnHit;

        public void OnTick(HitboxFlag flag, in FlagContext context)
        {
            OnHit?.Invoke();
        }
    }
}