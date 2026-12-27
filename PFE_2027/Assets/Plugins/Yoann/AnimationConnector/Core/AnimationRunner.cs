using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AnimationConnector
{
    // Plays an IAnimationData and gives the clip time to the handlers of its flags: each handler turns it into
    // enter / tick / exit from its own flag's Window. The runner knows no kind of flag and keeps no state per flag.
    // Each runner has its own handlers (one per flag type): its owner gets them with TryGetHandler to plug its reactions.
    // The owner ticks it from its own LateUpdate.
    public class AnimationRunner : IAnimationRunner
    {
        private readonly ActionAnimator actionAnimator;

        // This runner's handlers by flag type, created the first time they are needed (null: the flag has none)
        private readonly Dictionary<Type, IFlagHandler> handlers = new();

        // The flags of the current action with their handler, filled at Play
        private readonly List<FlagBinding> bindings = new();

        public IAnimationData Current => current;

        // An action is playing (Current is set)
        public bool IsRunning => current != null;

        private IAnimationData current;
        private int playID = -1;
        private float time = -1f;          // last evaluated clip time (-1: nothing evaluated yet)
        private float playSeconds;         // real duration of one play of the current action
        private float startTime;           // Time.time when the current action started

        public AnimationRunner(ActionAnimator actionAnimator)
        {
            this.actionAnimator = actionAnimator;
        }

        // This runner's handler of that type, to plug the owner's reactions (hits, displacements...).
        // False if it is not a registered handler (its assembly doesn't reference the package, or the generator didn't run)
        public bool TryGetHandler<THandler>(out THandler handler) where THandler : class, IFlagHandler
        {
            handler = FlagHandlerRegistry.TryGetFlagType(typeof(THandler), out Type flagType)
                ? GetOrCreateHandler(flagType) as THandler
                : null;

            return handler != null;
        }

        public void Play(IAnimationData data)
        {
            // The previous action is interrupted: its open flags are closed first (the new clip replaces its animation)
            Close(false);

            if (data == null || data.AnimationClip == null)
            {
                Object context = data as Object;
                Debug.LogError($"[AnimationRunner] '{(context != null ? context.name : "null")}' has no animation clip.", context);
                return;
            }

            int id = actionAnimator.Play(data.AnimationClip, duration: data.PlaySeconds, end: data.EndMode);
            if (id < 0)
                return;

            current = data;
            playID = id;
            playSeconds = data.PlaySeconds;
            startTime = Time.time;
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
        public bool TryGetFlag<TFlag>(out TFlag flag) where TFlag : class, IConnectorFlag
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

        private IFlagHandler GetOrCreateHandler(Type flagType)
        {
            if (handlers.TryGetValue(flagType, out IFlagHandler handler))
                return handler;

            // A flag without handler is remembered too (null): no registry lookup the next time
            FlagHandlerRegistry.TryCreate(flagType, out handler);
            handlers.Add(flagType, handler);
            return handler;
        }

        // Pairs each flag of the action with this runner's handler of its type, once per action, not every tick
        private void Bind(ReadOnlySpan<IConnectorFlag> flags)
        {
            bindings.Clear();

            for (int i = 0; i < flags.Length; i++)
            {
                IConnectorFlag flag = flags[i];
                bindings.Add(new FlagBinding(flag, flag != null ? GetOrCreateHandler(flag.GetType()) : null));
            }
        }

        private void Evaluate(float now)
        {
            int evaluatingID = playID;
            var context = new FlagContext(this, playID, now, time, playSeconds, Time.time - startTime);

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
            var context = new FlagContext(this, playID, time, time, playSeconds, Time.time - startTime);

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
