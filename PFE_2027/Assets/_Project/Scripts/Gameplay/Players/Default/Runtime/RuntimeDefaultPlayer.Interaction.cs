using System;
using System.Collections.Generic;
using PFE.Gameplay.Entities;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Pool;
using PFE.Gameplay.Interactions;

namespace PFE.Gameplay.Players.Default
{
    public partial class RuntimeDefaultPlayer
    {
        public void Interact()
        {
            if(Address.TryGetComponentRef<InteractLauncherComponent>(out var interactLauncherRef))
                interactLauncherRef.GetValue().RequestInteract();
        }
    }
}
