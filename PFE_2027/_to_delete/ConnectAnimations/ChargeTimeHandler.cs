using AnimationConnector;
using PFE.Core.ConnectAnimations;
using PFE.Core.Fight.Charges;

namespace PFE.Gameplay.ConnectAnimations.Handlers
{
    // A charge level moves on to its Next level once its ChargeTime elapsed
    public sealed class ChargeTimeHandler : IFlagHandler<ChargeTime>
    {
        public void OnTick(ChargeTime flag, in FlagContext context)
        {
            if (context.elapsed < flag.Duration || context.runner.Current is not ChargeData level || level.Next == null)
                return;

            // The same charge goes on with its next level
            context.runner.Play(level.Next);
        }
    }
}
