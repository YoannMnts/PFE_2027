namespace AnimationConnector
{
    // A flag that happens on a single moment of the clip (a sound, a VFX...): an instant window
    public interface IFrameFlag : IConnectorFlag
    {
        // Normalized time of the clip [0, 1], like the windows
        float Frame { get; }

        TimeWindow IConnectorFlag.Window => TimeWindow.At(Frame);
    }
}
