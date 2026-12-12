using PFE.Core.Characters.Players;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.NPCs;

namespace PFE.Gameplay.Npcs
{
    public partial class PlayerCharacter : Character<PlayerData>
    {
        public override void SetupEntity(PlayerData data, EntitySetupContext context)
        {
            base.SetupEntity(data, context);
            
            var address = context.address;

            address.AddComponent(new PlayerTagComponent());
            address.AddComponent(new PlayerAllyComponent(true));
        }
    }
}