using PFE.Core.Databases;
using PFE.Core.Fight;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PFE.Core.Characters
{
    // Common base so any NPC data can be referenced from a serialized field (SpawnPoint...)
    public abstract class NpcData : CharacterData
    {
        [field: SerializeField, BoxGroup("Metrics")]
        public bool IsPlayerAlly { get; private set; }
        
        [field: SerializeField, BoxGroup("Metrics")]
        public float Speed { get; private set; }
        
        [field: SerializeField, BoxGroup("Hitboxes")]
        public AttackData AttackData { get;  private set; }
        
        [field: SerializeField, BoxGroup("References")]
        public Transform Prefab { get; private set; }
    }
}
