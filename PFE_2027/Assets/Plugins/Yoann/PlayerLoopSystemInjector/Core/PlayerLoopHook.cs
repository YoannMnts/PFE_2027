using System;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PlayerLoopSystemInjector.Core
{
    public sealed partial class PlayerLoopHook : IDisposable
    {
        public Type Owner { get; private set; }
        
        private readonly Action action;
        private readonly PlayerLoopSystem.UpdateFunction tick;
        private bool isDisposed = false;

        public PlayerLoopHook(Type owner, LoopType updateType, Action action)
        {
            this.Owner = owner;
            this.action = action;
            
            tick = Run;
            
            var loop = PlayerLoop.GetCurrentPlayerLoop();
            var system = new PlayerLoopSystem{type = owner, updateDelegate = tick};
            if(!PlayerLoopUtility.Insert(ref loop, GetPhase(updateType), system))
                throw new InvalidOperationException($"[PlayerLoopHook] Phase {updateType} not found in the PlayerLoop.");

            PlayerLoop.SetPlayerLoop(loop);

#if UNITY_EDITOR
            EditorApplication.playModeStateChanged += OnPlayModeChange;
#endif
        }

        // LoopType -> Unity PlayerLoop phase (also used by the Systems editor tool)
        public static Type GetPhase(LoopType loopType) => loopType switch
            {
                LoopType.FixedUpdate => typeof(FixedUpdate),
                LoopType.LateUpdate => typeof(PreLateUpdate),
                _ => typeof(Update)
            };

#if UNITY_EDITOR
        private void OnPlayModeChange(PlayModeStateChange state)
        {
            if(state == PlayModeStateChange.ExitingPlayMode)
                Dispose();
        }
#endif

        private void Run()
        {
            BeginSample();
            try
            {
                action();
            }
            catch (Exception e)
            {
                RecordError();
                UnityEngine.Debug.LogException(e);
            }
            finally
            {
                EndSample();
            }
        }
        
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