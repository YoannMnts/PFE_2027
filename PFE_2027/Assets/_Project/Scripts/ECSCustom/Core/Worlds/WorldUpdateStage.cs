namespace PFE.Core.ECS
{
    public enum WorldUpdateStage
    {
        Initialization,
        Systems,
        EventReactions,
        Cleaning
    }
}