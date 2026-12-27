using AnimationConnector;
using PFE.Core.ConnectAnimations;

namespace PFE.Gameplay.ConnectAnimations.Handlers
{
    // The clip crosses the flag's frame: the action goes on with its charge level
    public sealed class ChargeUpHandler : IFlagHandler<ChargeUp>
    {
        public void OnEnter(ChargeUp flag, in FlagContext context)
        {
            if (flag.Charge != null)
                context.runner.Play(flag.Charge);
        }
    }
}
