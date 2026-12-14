using PFE.Core.Databases;
using PFE.Core.InteractableObjects;
using PFE.Core.Scripts.DataMapping.Interfaces;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.NPCs;

namespace PFE.Gameplay.Interactions
{
    public class InteractableObject<TData> : IInteractableObject<TData>
        where TData : InteractableObjectData
    {
        public virtual void Setup(TData data, EntitySetupContext context)
        {
            var address = context.address;

            address.AddComponent(new InteractableTagComponent());
        }
    }
}