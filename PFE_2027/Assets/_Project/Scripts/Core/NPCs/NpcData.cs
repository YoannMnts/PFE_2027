

using Sirenix.OdinInspector;
using UnityEngine;
using PFE.Core.Databases;
using PFE.Core.Fight;

namespace PFE.Core.NPCs
{
    // Common base so any NPC data can be referenced from a serialized field (SpawnPoint...)
    public abstract class NpcData : GameDatabaseObject, INpcData
    {
        [field: SerializeField, BoxGroup("Description")]
        public string Name { get; private set; }
        

        [field: SerializeField, Range(0f, 100f), BoxGroup("Metrics")]
        public float MaxHealth { get; private set; }
        
        [field: SerializeField, BoxGroup("Metrics")]
        public bool IsPlayerAlly { get; private set; }
        
        [field: SerializeField, BoxGroup("Metrics")]
        public float Speed { get; private set; }

        
        [field: SerializeField, BoxGroup("Hitboxes")]
        public AttackData AttackData { get;  private set; }
        
        [field: SerializeField, BoxGroup("Hitboxes")]
        public PushbackData PushbackData { get; private set; }
        
        
        [field: SerializeField, BoxGroup("References")]
        public Transform Prefab { get; private set; }
    }
}
