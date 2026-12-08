using System;

namespace CustomECS
{
    public static class ComponentRegistry
    {
        public const int MAX_COMPONENTS = ComponentMask.MAX_COMPONENTS;
        
        private static int index;
        private static readonly Type[] IDMapping;

        static ComponentRegistry()
        {
            index = 0;
            IDMapping = new Type[MAX_COMPONENTS];
        }
        
        internal static int Next<T>() where T : struct, IEntityComponent
        {
            var next = index++;
            
            if (next >= IDMapping.Length)
                throw new InvalidOperationException($"Too many component types (max {MAX_COMPONENTS}): {typeof(T).Name}");
            
            IDMapping[next] = typeof(T);
            return next;
        }
        
        
    }
}