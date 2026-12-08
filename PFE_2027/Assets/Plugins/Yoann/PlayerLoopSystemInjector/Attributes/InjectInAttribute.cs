using System;
using PlayerLoopSystemInjector.Core;

namespace PlayerLoopSystemInjector.Attributes
{
    // Plugs the method named after 'loopType' (void Update/LateUpdate/FixedUpdate(float)) into the PlayerLoop.
    // Several [InjectIn] on one type: one per phase, each with its own order. The type must be partial.
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true, Inherited = false)]
    public sealed class InjectInAttribute : Attribute
    {
        public readonly LoopType loopType;
        public readonly int order;

        public InjectInAttribute(LoopType loopType, int order = 0)
        {
            this.loopType = loopType;
            this.order = order;
        }
    }
}
