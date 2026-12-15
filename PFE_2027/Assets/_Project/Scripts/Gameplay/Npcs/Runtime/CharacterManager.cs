using CustomECS;
using PFE.Core.Area;
using PFE.Core.Characters;
using PFE.Core.Scripts.DataMapping;
using PFE.Gameplay.Scripts.Components;
using PFE.Gameplay.Areas;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.NPCs;

namespace PFE.Gameplay.Npcs
{
    public class CharacterManager
    {
        public World World => context.gameMode.World;
        
        public readonly RuntimeEntityRegistry runtimeEntityRegistry = new(64);
        
        private readonly CrossRoadGameModeContext context;
        
        public CharacterManager(CrossRoadGameModeContext context)
        {
            this.context = context;
        }
        
        public bool TryCreate(CharacterData data) => TryCreate(data, out _);
        public bool TryCreate(CharacterData data, out EntityAddress address)
        {
            if (!data.TryGet(out ICharacterContainer container))
            {
                address = new EntityAddress(World, Entity.None);
                return false;
            }
            
            var entity = World.CreateEntity();
            address = new EntityAddress(World, entity);
            
            var setupContext = new EntitySetupContext(context, address);
            container.SetupEntity(data, setupContext);
            
            return true;
        }

        
        public void Bind(Entity entity, IRuntimeCharacterEntity runtimeCharacterEntity)
        {
            runtimeEntityRegistry.Set(entity.id, runtimeCharacterEntity);
            var address = new EntityAddress(context.gameMode.World, entity);
            runtimeCharacterEntity.Bind(context, address);
        }
    }
}
