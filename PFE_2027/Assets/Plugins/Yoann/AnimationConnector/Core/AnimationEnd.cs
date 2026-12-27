namespace AnimationConnector
{
    // What a clip does when it reaches its end
    public enum AnimationEnd
    {
        Stop,   // the action ends (the locomotion fades back in)
        Loop,   // starts again from the beginning, until something stops it
        Hold,   // stays on its last frame, until something stops it
    }
}
