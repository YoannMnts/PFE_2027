using System;

namespace CustomECS
{
    [AttributeUsage(AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
    public class UpdateSystemAttribute  : Attribute
    {
        public readonly WorldUpdateStage stage;
        public readonly int order;

        public UpdateSystemAttribute(WorldUpdateStage stage = WorldUpdateStage.Systems, int order = 0)
        {
            this.order = order;
            this.stage = stage;
        }
    }
}