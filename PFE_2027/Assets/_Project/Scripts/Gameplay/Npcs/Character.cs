using PFE.Core.Characters;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.NPCs;

namespace PFE.Gameplay.Npcs
{
    public abstract class Character<TData> : ICharacter<TData> 
        where TData : CharacterData
    {
        public virtual void SetupEntity(TData data, EntitySetupContext context)
        {
            var address = context.address;
            address.AddComponent(new PositionComponent());
            address.AddComponent(new HealthComponent(data.MaxHealth));
            
            if (data.PushbackData != null)
                address.AddComponent(new KnockbackReceiverComponent(data.PushbackData));
        }
    }
}