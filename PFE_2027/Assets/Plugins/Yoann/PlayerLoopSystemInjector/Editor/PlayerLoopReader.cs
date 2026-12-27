using System;
using System.Collections.Generic;
using PlayerLoopSystemInjector.Core;
using UnityEngine.LowLevel;

namespace PlayerLoopSystemInjector.Editor
{
    internal static class PlayerLoopReader
    {
        public static List<Type> GetSystems(LoopType loopType)
        {
            List<Type> systems = new();
            Type phaseType = PlayerLoopHook.GetPhase(loopType);

            foreach (PlayerLoopSystem phase in PlayerLoop.GetCurrentPlayerLoop().subSystemList)
            {
                if (phase.type != phaseType)
                    continue;

                foreach (PlayerLoopSystem system in phase.subSystemList)
                {
                    if (system.updateDelegate != null)
                        systems.Add(system.type);
                }
            }

            return systems;
        }
    }
}