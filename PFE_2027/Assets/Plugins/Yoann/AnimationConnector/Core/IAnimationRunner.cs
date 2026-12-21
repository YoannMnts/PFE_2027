namespace AnimationConnector
{
    public interface IAnimationRunner
    {
        AnimationData Current { get; }
        public bool IsRunning => Current != null;

        public void Play(AnimationData data);
        void LateUpdate();
        void End();
        public bool TryGetFlag<TFlag>(out TFlag flag) where TFlag : IConnectorFlag;
    }
}
