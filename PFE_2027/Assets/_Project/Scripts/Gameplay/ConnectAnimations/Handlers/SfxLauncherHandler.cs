using AnimationConnector;
using PFE.Core.ConnectAnimations;
using PFE.Core.GameControllers;

namespace PFE.Gameplay.ConnectAnimations.Handlers
{
    // The sound plays once, when the clip crosses its launch frame
    public sealed class SfxLauncherHandler : IFlagHandler<SfxLauncher>
    {
        public void OnEnter(SfxLauncher flag, in FlagContext context) => GameController.SfxManager.PlaySfx(flag.Clip);
    }
}
