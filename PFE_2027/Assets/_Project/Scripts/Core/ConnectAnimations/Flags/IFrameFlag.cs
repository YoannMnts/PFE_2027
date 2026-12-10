namespace PFE.Core.ConnectAnimations
{
    public interface IFrameFlag : IAnimationFlag
    {
        public FrameEvent Event { get; }
    }
}