using PFE.Core.Characters.Players;
using PFE.Core.GameControllers;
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

            // Leash rules come from the game settings: they belong to the "protect the pilgrim" mode, not to the character
            var settings = GameMetricsSettings.Current;
            address.AddComponent(new LeashComponent(settings.LeashRadius, settings.LeashPullBackSpeed));

            address.AddComponent(new FocusComponent(data.FocusRadius, data.FocusAngleWeight, data.FocusDistanceWeight));
            address.AddComponent(new FacingComponent());
        }
    }
}