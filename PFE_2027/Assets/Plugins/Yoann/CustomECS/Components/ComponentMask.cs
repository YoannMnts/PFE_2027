
namespace CustomECS
{
    public unsafe struct ComponentMask
    {
        private const int SIZE = 4;
        private const int BIT_SIZE = 64;
        
        public const int MAX_COMPONENTS = SIZE * BIT_SIZE;
        
        private fixed ulong bits[SIZE];

        public readonly bool IsEmpty
        { 
            get
            {
                for (int i = 0; i < SIZE; i++)
                    if(bits[i] != 0)
                        return false;
                
                return true;
            }
        }

        public void Set(int componentID)
        {
            bits[componentID/BIT_SIZE] |= 1UL << (componentID % BIT_SIZE);
        }

        public void Clear(int componentID)
        {
            bits[componentID/BIT_SIZE] &= ~ (1UL << (componentID % BIT_SIZE));
        }

        public readonly bool Has(int componentID)
        {
            return (bits[componentID/BIT_SIZE] & (1UL << (componentID % BIT_SIZE))) != 0;
        }

        public readonly bool MatchesAll(in ComponentMask other)
        {
            for (int i = 0; i < SIZE; i++)
                if ((bits[i] & other.bits[i]) != other.bits[i])
                    return false;
            
            return true;
        }
        
        public readonly bool MatchesAny(in ComponentMask other)
        {
            for (int i = 0; i < SIZE; i++)
                if((bits[i] & other.bits[i]) != 0)
                    return true;
            
            return false;
        }   

        // mask with one bit
        public static ComponentMask Of<T>() where T : struct, IEntityComponent
        {
            var mask = new ComponentMask();
            mask.Set(ComponentID<T>.Value);
            return mask;
        }
        
        // returns a copy + this bit (fluent)
        public readonly ComponentMask With<T>() where T : struct, IEntityComponent
        {
            var copy = this;
            
            var componentID = ComponentID<T>.Value;
            copy.Set(componentID);
            
            return copy;
        }        

        // foreach (int id in mask): ids whose bit is 1
        public Enumerator GetEnumerator()
        {
            return new Enumerator(this);
        }
        
        // A word without any bit: the enumerator jumps over its 64 ids at once
        private readonly bool IsWordEmpty(int word) => bits[word] == 0;
        
        public struct Enumerator
        {
            public int Current => index;
        
            private readonly ComponentMask mask;
            private int index;

            public Enumerator(ComponentMask mask)
            {
                this.mask = mask;
                index = -1;
            }

            public bool MoveNext()
            {
                while (++index < MAX_COMPONENTS)
                {
                    // Start of an empty word: skip it entirely
                    if ((index % BIT_SIZE == 0) && mask.IsWordEmpty(index / BIT_SIZE))
                    {
                        index += BIT_SIZE - 1;
                        continue;
                    }

                    if (mask.Has(index))
                        return true;
                }
                return false;
            }
        }
    }
}