using System;

namespace PFE.Core.ECS.Attributes
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public class UpdateInAttribute : Attribute
    {
        public readonly LoopType updateType;
        public readonly int order;

        public UpdateInAttribute(LoopType updateType, int order = 0)
        {
            this.updateType = updateType;
            this.order = order;
        }
    }
}