using CustomECS;
using PFE.Core.InteractableObjects;
using PFE.Core.Scripts.DataMapping.Attributes;
using PFE.Core.Scripts.DataMapping.Interfaces;
using PFE.Gameplay.Scripts.NPCs;

namespace PFE.Gameplay.Interactions
{
    [GenerateContainer]
    public interface IInteractableObject<in TData> : IBehaviour<TData>
        where TData : InteractableObjectData
    {
        [AddToContainer]
        public void Setup(TData data, EntitySetupContext context);
    }
}