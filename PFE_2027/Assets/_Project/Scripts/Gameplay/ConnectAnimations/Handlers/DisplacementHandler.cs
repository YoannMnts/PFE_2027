using AnimationConnector;
using PFE.Core.ConnectAnimations;

namespace PFE.Gameplay.ConnectAnimations.Handlers
{
    // A Displacement window opens: the displacement and the real length of its window in seconds
    public delegate void DisplacementStarted(Displacement displacement, float duration);

    // The Displacement flags of one runner: its owner plugs OnStarted to move
    public sealed class DisplacementHandler : IFlagHandler<Displacement>
    {
        public event DisplacementStarted OnStarted;

        public void OnEnter(Displacement flag, in FlagContext context)
        {
            TimeWindow window = flag.Window;
            OnStarted?.Invoke(flag, (window.End - window.Start) * context.playSeconds);
        }
    }
}
