namespace AnimationConnector
{
    // What a handler knows when it is called
    public readonly struct FlagContext
    {
        public readonly IAnimationRunner runner;   // the runner playing: its current action, or start another one
        public readonly int playID;                // this play of the action: changes on every Play, even of the same data
        public readonly float time;                // normalized clip time now [0, 1]
        public readonly float previousTime;        // at the previous tick (-1 before the first one)
        public readonly float playSeconds;         // real duration of one play of the clip in seconds
        public readonly float elapsed;             // seconds since this play started (keeps counting across loops)

        public FlagContext(IAnimationRunner runner, int playID, float time, float previousTime, float playSeconds,
            float elapsed)
        {
            this.runner = runner;
            this.playID = playID;
            this.time = time;
            this.previousTime = previousTime;
            this.playSeconds = playSeconds;
            this.elapsed = elapsed;
        }
    }
}
