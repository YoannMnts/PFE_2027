

using PFE.Core.Characters;
using PFE.Core.Fight.Competences;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PFE.Core.Characters.Pilgrims
{
    [CreateAssetMenu(menuName = "PFE/Npcs/Pilgrims/Pilgrim", fileName = "Pilgrim")]
    public class PilgrimData : NpcData
    {
        [field:  SerializeField, Range(0, 10), BoxGroup("Metrics")]
        public float TargetPositionDistance { get;  private set; }
        
        [field:  SerializeField, BoxGroup("Competences")]
        public CompetenceData[] CompetenceData { get; private set; }
    }
}