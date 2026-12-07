namespace PFE.Core.ECS
{
    // A deferred structural change, implemented by a struct. Recorded in a CommandBuffer and executed
    // once the SystemGroup that recorded it has finished. A new command only needs a new struct.
    public interface ICommand
    {
        void Execute(World world);
    }
}
