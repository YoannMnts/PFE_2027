using System;
using System.Collections.Generic;
using UnityEngine.LowLevel;

namespace PlayerLoopSystemInjector.Core
{
    public static class PlayerLoopUtility
    {
        public static bool Insert(ref PlayerLoopSystem loop, Type phase, PlayerLoopSystem system, int index = -1)
        {
            if (loop.type == phase)
            {
                var children = new List<PlayerLoopSystem>(loop.subSystemList ?? Array.Empty<PlayerLoopSystem>());
                children.Insert(index < 0 || index > children.Count ? children.Count : index, system);
                loop.subSystemList = children.ToArray();
                return true;
            }
            
            if(loop.subSystemList == null)
                return false;

            for (int i = 0; i < loop.subSystemList.Length; i++)
            {
                var subSystem = loop.subSystemList[i];
                if(!Insert(ref subSystem, phase, system, index))
                    continue;
                
                loop.subSystemList[i] = subSystem;
                return true;
            }
            
            return false;
        }

        public static void Remove(ref PlayerLoopSystem loop, PlayerLoopSystem.UpdateFunction updateDelegate)
        {
            if(loop.subSystemList == null)
                return;
            
            var children = new List<PlayerLoopSystem>(loop.subSystemList ?? Array.Empty<PlayerLoopSystem>());
            children.RemoveAll(child => child.updateDelegate == updateDelegate);

            for (int i = 0; i < children.Count; i++)
            {
                var child = children[i];
                Remove(ref child, updateDelegate);
                children[i] = child;
            }
            
            loop.subSystemList = children.ToArray();
        }
    }
}