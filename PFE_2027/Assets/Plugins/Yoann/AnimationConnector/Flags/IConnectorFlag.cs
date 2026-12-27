namespace AnimationConnector
{
    // Any flag of an AnimationData. The runner only knows its Window: it never checks what kind of flag it is
    public interface IConnectorFlag
    {
        // When the flag is active in the clip (normalized). The whole action by default: a flag with a window
        // (hitbox, combo...) or an instant (a sound: Start == End) gives its own
        TimeWindow Window => TimeWindow.WHOLE;
    }
}
