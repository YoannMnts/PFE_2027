namespace PlayerLoopSystemInjector.Core
{
    public enum LoopType
    {
        FixedUpdate,    // once per physics step (0 to several times a frame)
        Update,         // once per frame, with the MonoBehaviour Updates
        LateUpdate,     // once per frame, with the LateUpdates
    }
}