using PFE.Core.Scripts.DataMapping.Interfaces;
using Sirenix.OdinInspector;
using UnityEngine;
using PFE.Core.ConnectAnimations;

namespace PFE.Core.Fight
{
    public abstract class AttackData : AnimationData, IData
    {
        [field : SerializeField, BoxGroup("Metrics")]
        public float AttackRange  { get; private set; }
    }
}