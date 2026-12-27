using System;
using System.Collections.Generic;

namespace AnimationConnector
{
    // Every flag handler of the project, registered by the generated code before any scene. It only knows how to
    // create them: each AnimationRunner creates its own instances, so a handler can keep state for its runner
    public static class FlagHandlerRegistry
    {
        private static readonly Dictionary<Type, Func<IFlagHandler>> factories = new();   // flag type -> its handler's creation
        private static readonly Dictionary<Type, Type> flagTypes = new();                  // handler type -> the flag type it handles

        public static void Register<TFlag, THandler>(Func<THandler> create)
            where TFlag : class, IConnectorFlag
            where THandler : class, IFlagHandler<TFlag>
        {
            factories[typeof(TFlag)] = create;
            flagTypes[typeof(THandler)] = typeof(TFlag);
        }

        // A new handler for this flag type (false: no handler, the flag is only read)
        public static bool TryCreate(Type flagType, out IFlagHandler handler)
        {
            if (factories.TryGetValue(flagType, out Func<IFlagHandler> create))
            {
                handler = create();
                return true;
            }

            handler = null;
            return false;
        }

        public static bool TryGetFlagType(Type handlerType, out Type flagType)
            => flagTypes.TryGetValue(handlerType, out flagType);
    }
}
