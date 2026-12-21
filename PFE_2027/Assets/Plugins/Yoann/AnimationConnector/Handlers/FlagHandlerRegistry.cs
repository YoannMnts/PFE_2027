using System;
using System.Collections.Generic;

namespace AnimationConnector
{
    public static class FlagHandlerRegistry
    {
        private static readonly Dictionary<Type, IFlagHandler> handlers = new();

        public static void Register<TFlag>(IFlagHandler<TFlag> handler) where TFlag : IConnectorFlag 
            => handlers[typeof(TFlag)] = handler;
        
        public static bool TryGet(Type type, out IFlagHandler handler)
            => handlers.TryGetValue(type, out handler);
    }
}