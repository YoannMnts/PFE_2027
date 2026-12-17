using CustomECS;
using Helteix.Tools.Phases;
using Helteix.Tools.Phases.Listeners;
using PFE.Core.InteractableObjects;
using PFE.Core.Scripts.DataMapping;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires;
using UnityEngine;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Inventories;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.NPCs;

namespace PFE.Gameplay.Interactions
{
    public class RuntimeChest : RuntimeInteractableObject
    {
        public override void LaunchInteract()
        {
            var world = Address.world;
            var inventoryPhase = new InventoryPhase(world);
            inventoryPhase.RunAndForget();
        }
    }
}