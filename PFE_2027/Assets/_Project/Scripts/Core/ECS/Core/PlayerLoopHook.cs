using System;
using UnityEditor;
using UnityEngine.LowLevel;

namespace PFE.Core.ECS
{
    public sealed class PlayerLoopHook : IDisposable
    {
        private readonly PlayerLoopSystem.UpdateFunction tick;
        private bool isDisposed = false;

        public PlayerLoopHook(Type owner, Type updateType, Action tick)
        {
            this.tick = new PlayerLoopSystem.UpdateFunction(tick);
            
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            var system = new PlayerLoopSystem{type = owner, updateDelegate = this.tick};
            if(!PlayerLoopUtility.Insert(ref loop, updateType, system))
                throw new InvalidOperationException($"[PlayerLoopHook] Phase {updateType} not found in the PlayerLoop.");

            PlayerLoop.SetPlayerLoop(loop);

#if UNITY_EDITOR
            EditorApplication.playModeStateChanged += OnPlayModeChange;
#endif
        }

#if UNITY_EDITOR
        private void OnPlayModeChange(PlayModeStateChange state)
        {
            if(state == PlayModeStateChange.ExitingEditMode)
                Dispose();
        }
#endif

        public void Dispose()
        {
            if(isDisposed)
                return;
            
            isDisposed = true;
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            PlayerLoopUtility.Remove(ref loop, this.tick);
            PlayerLoop.SetPlayerLoop(loop);
            
#if UNITY_EDITOR
            EditorApplication.playModeStateChanged -= OnPlayModeChange;
#endif
        }
    }
}