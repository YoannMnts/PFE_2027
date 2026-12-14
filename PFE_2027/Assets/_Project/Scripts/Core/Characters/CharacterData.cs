using PFE.Core.Databases;
using PFE.Core.Fight;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PFE.Core.Characters
{
    public abstract class CharacterData : GameDatabaseObject, ICharacterData
    {
        [field: SerializeField, BoxGroup("Description")]
        public string Name { get; private set; }
        
        [field: SerializeField, BoxGroup("Metrics")]
        public float MaxHealth { get; private set; }
        
        [field: SerializeField, BoxGroup("References")]
        public PushbackData PushbackData { get; private set; }
    }
}