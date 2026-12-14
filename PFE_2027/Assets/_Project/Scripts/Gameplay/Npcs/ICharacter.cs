using PFE.Core.Scripts.DataMapping.Attributes;
using PFE.Core.Scripts.DataMapping.Interfaces;
using UnityEngine;
using CustomECS;
using PFE.Core.Characters;
using PFE.Gameplay.Scripts.NPCs;

namespace PFE.Gameplay.Npcs
{
    // Single mapper domain for every NPC -> generates INpcContainer
    [GenerateContainer]
    public interface ICharacter<in TData> : IBehaviour<TData> where TData : CharacterData
    {
        [AddToContainer]
        void SetupEntity(TData data, EntitySetupContext context);
    }
}
