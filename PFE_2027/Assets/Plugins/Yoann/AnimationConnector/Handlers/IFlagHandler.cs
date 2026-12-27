namespace AnimationConnector
{
    // What the runner calls: once per tick for every flag that has a handler, and once when the action stops
    public interface IFlagHandler
    {
        void Update(IConnectorFlag flag, in FlagContext context);
        void Close(IConnectorFlag flag, in FlagContext context);
    }

    // What a handler implements: only the moments it needs. The bridge turns the clip time into these moments
    // from the flag's own Window (stateless: previous time vs current time), once for every handler
    public interface IFlagHandler<in TFlag> : IFlagHandler where TFlag : class, IConnectorFlag
    {
        void IFlagHandler.Update(IConnectorFlag flag, in FlagContext context)
        {
            TFlag typed = (TFlag)flag;
            TimeWindow window = flag.Window;

            bool wasInside = context.previousTime >= 0f && window.IsContains(context.previousTime);
            bool inside = window.IsContains(context.time);
            bool crossed = window.Overlaps(context.previousTime, context.time);   // also a window shorter than a tick

            if (!wasInside && (inside || crossed))
                OnEnter(typed, context);

            if (inside)
                OnTick(typed, context);
            else if (wasInside || crossed)
                OnExit(typed, context);
        }

        // The action stops (end of clip, interruption, cancel) while the window is still open
        void IFlagHandler.Close(IConnectorFlag flag, in FlagContext context)
        {
            if (context.time >= 0f && flag.Window.IsContains(context.time))
                OnExit((TFlag)flag, context);
        }

        void OnEnter(TFlag flag, in FlagContext context) { }
        void OnTick(TFlag flag, in FlagContext context) { }
        void OnExit(TFlag flag, in FlagContext context) { }
    }
}
