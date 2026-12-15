using PFE.Core.Characters;
using PFE.Core.Databases;
using UnityEngine;

namespace PFE.Core.Fight.Competences
{
    public abstract class CompetenceData : AttackData, ICompetenceData
    {
        [field : SerializeField]
        public string Name { get; private set; }
        
        [field : SerializeField]
        public string Description { get; private set; }
        
        [field : SerializeField]
        public float ChargeDuration { get; private set; }
        
        [field : SerializeField]
        public bool IsDiscovered { get;  private set; }
    }
}