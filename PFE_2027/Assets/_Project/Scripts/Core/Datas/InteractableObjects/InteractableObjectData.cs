using PFE.Core.Databases;
using PFE.Core.Scripts.DataMapping.Interfaces;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PFE.Core.InteractableObjects
{
    public abstract class InteractableObjectData : GameDatabaseObject, IData
    {
        [field: SerializeField, BoxGroup("Description")]
        public string Name { get; private set; }
        
        [field: SerializeField, BoxGroup("Description")]
        public string Description { get; private set; }
    }
}