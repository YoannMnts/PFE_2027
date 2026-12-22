using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimationConnector
{
    // Plays an AnimationData and gives the clip time to the handlers of its flags: each handler turns it into
    // enter / tick / exit from its own flag's Window. The runner knows no kind of flag and keeps no state per flag.
    // The owner ticks it from its own LateUpdate.
    public class AnimationRunner : IAnimationRunner
    {
        public event Action<IReadOnlyList<FlagBinding>> OnFlagBounds;
        
        private readonly ActionAnimator actionAnimator;
        private readonly object owner;

        public AnimationData Current => current;

        private AnimationData current;
        private int playID = -1;
        private float time = -1f;          // last evaluated clip time (-1: nothing evaluated yet)

        // The flags of the current action with their handler, filled at Play. Only grows: no allocation once warm
        private readonly List<FlagBinding> bindings = new();

        public AnimationRunner(ActionAnimator actionAnimator, object owner)
        {
            this.actionAnimator = actionAnimator;
            this.owner = owner;
        }

        public void Play(AnimationData data)
        {
            // The previous action is interrupted: its open flags are closed first (the new clip replaces its animation)
            Close(false);

            if (data == null || data.AnimationClip == null)
            {
                Debug.LogError($"[AnimationRunner] '{(data != null ? data.name : "null")}' has no animation clip.", data);
                return;
            }

            int id = actionAnimator.Play(data.AnimationClip, duration: data.AnimationClip.length);
            if (id < 0)
                return;

            current = data;
            playID = id;
            time = -1f;
            Bind(data.Flags);

            // First evaluation right away at the start of the clip: a flag active from 0 is already entered
            Evaluate(0f);
        }

        public void LateUpdate()
        {
            if (current == null)
                return;

            // The clip ended, or another animation took its place
            if (!actionAnimator.TryGetNormalizedTime(playID, out float now))
            {
                Close(stopClip: false);
                return;
            }

            // Looped clip: the open flags close, then everything opens again from the start
            if (now < time)
            {
                if (!CloseFlags())
                    return;
                time = -1f;
            }

            Evaluate(now);
        }

        // Stops the action from outside (cancel, death...): its open flags are closed and its clip stopped
        public void End() => Close(stopClip: true);

        // Asked on demand: active = its Window contains the current clip time. No list rebuilt every tick
        public bool TryGetFlag<TFlag>(out TFlag flag) where TFlag : IConnectorFlag
        {
            if (current != null && time >= 0f)
            {
                for (int i = 0; i < bindings.Count; i++)
                {
                    if (bindings[i].flag is TFlag typed && typed.Window.IsContains(time))
                    {
                        flag = typed;
                        return true;
                    }
                }
            }

            flag = default;
            return false;
        }

        // ---------------------------------------------------------------- internals

        // Looks up the handler of each flag once per action, not every tick
        private void Bind(ReadOnlySpan<IConnectorFlag> flags)
        {
            for (int i = 0; i < flags.Length; i++)
            {
                IConnectorFlag flag = flags[i];
                IFlagHandler handler = flag != null && FlagHandlerRegistry.TryGet(flag.GetType(), out IFlagHandler found) ? found : null;
                bindings.Add(new FlagBinding(flag, handler));
            }
            
            OnFlagBounds?.Invoke(bindings);
        }

        private void Evaluate(float now)
        {
            int evaluatingID = playID;
            var context = new FlagContext(this, owner, now, time, current.AnimationClip.length);

            for (int i = 0; i < bindings.Count; i++)
            {
                FlagBinding binding = bindings[i];
                if (binding.handler == null)
                    continue;

                binding.handler.Update(binding.flag, context);

                // A handler started another action: this one is over, stop reading its flags
                if (playID != evaluatingID)
                    return;
            }

            time = now;
        }

        private void Close(bool stopClip)
        {
            if (current == null)
                return;

            int closingID = playID;
            CloseFlags();

            if (stopClip && closingID >= 0)
                actionAnimator.Stop(closingID);

            if (playID == closingID)
            {
                current = null;
                playID = -1;
                time = -1f;
            }
        }

        // Exit for the flags whose window is still open. A handler must not start another action from OnExit:
        // false when one did (the remaining flags of the old action are not closed)
        private bool CloseFlags()
        {
            int closingID = playID;
            var context = new FlagContext(this, owner, time, time, current.AnimationClip.length);

            for (int i = 0; i < bindings.Count; i++)
            {
                FlagBinding binding = bindings[i];
                binding.handler?.Close(binding.flag, context);

                if (playID != closingID)
                    return false;
            }

            return true;
        }
    }
}
