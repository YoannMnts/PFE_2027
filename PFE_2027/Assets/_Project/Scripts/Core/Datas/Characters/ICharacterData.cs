using PFE.Core.Fight;
using PFE.Core.Scripts.DataMapping.Interfaces;

namespace PFE.Core.Characters
{
    public interface ICharacterData : IData
    {
        public string Name { get; }
        public float MaxHealth { get; }
        public PushbackData PushbackData { get; }
    }
}