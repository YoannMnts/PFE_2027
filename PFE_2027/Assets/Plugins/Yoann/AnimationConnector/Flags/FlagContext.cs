namespace AnimationConnector
{
    // What a handler knows when it is called
    public readonly struct FlagContext
    {
        public readonly IAnimationRunner runner;   // to start another action from a handler (combo, dash chain...)
        public readonly object owner;              // who plays: the game's handlers turn it into what they need
        public readonly float time;                // normalized clip time now [0, 1]
        public readonly float previousTime;        // at the previous tick (-1 before the first one)
        public readonly float playSeconds;         // length of the action in seconds (a window's duration = width * playSeconds)

        public FlagContext(IAnimationRunner runner, object owner, float time, float previousTime, float playSeconds)
        {
            this.runner = runner;
            this.owner = owner;
            this.time = time;
            this.previousTime = previousTime;
            this.playSeconds = playSeconds;
        }
    }
}
