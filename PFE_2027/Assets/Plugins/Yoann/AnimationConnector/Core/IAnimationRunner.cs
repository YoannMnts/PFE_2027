namespace AnimationConnector
{
    public interface IAnimationRunner
    {
        IAnimationData Current { get; }
        public bool IsRunning => Current != null;

        public void Play(IAnimationData data);
        void LateUpdate();
        void End();
        public bool TryGetFlag<TFlag>(out TFlag flag) where TFlag : class, IConnectorFlag;

        // This runner's own handler of that type, to plug the owner's reactions (hits, displacements...)
        bool TryGetHandler<THandler>(out THandler handler) where THandler : class, IFlagHandler;
    }
}
