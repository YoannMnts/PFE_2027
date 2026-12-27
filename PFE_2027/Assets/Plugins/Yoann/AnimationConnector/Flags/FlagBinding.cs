namespace AnimationConnector
{
    // A flag of an AnimationData with the handler of its type (null: no handler, the flag is only read)
    public readonly struct FlagBinding
    {
        public readonly IConnectorFlag flag;
        public readonly IFlagHandler handler;

        public FlagBinding(IConnectorFlag flag, IFlagHandler handler)
        {
            this.flag = flag;
            this.handler = handler;
        }
    }
}
