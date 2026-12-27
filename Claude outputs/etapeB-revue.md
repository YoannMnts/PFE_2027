# Étape B (version « une instance de handler par runner ») — revue

Rien n'est encore écrit sur ton PC. Ce document contient tout le code qui sera appliqué.

Le préfixe `Package/` correspond à `Assets/Plugins/Yoann/AnimationConnector/` :

- dans `Core/` : `AnimationRunner.cs`, `IAnimationRunner.cs`, `IAnimationData.cs` (nouveau) ;
- dans `Flags/` : `FlagContext.cs`, `IFrameFlag.cs` ;
- dans `Handlers/` : `FlagHandlerRegistry.cs` ;
- `FlagHandlerGenerator.cs` est dans `Generator~/AnimationConnectorGenerator/AnimationConnectorGenerator/`.

Le préfixe `Scripts/` correspond à `Assets/_Project/Scripts/`.

## Opérations sans code

**Déplacés dans `_to_delete/` (avec leur `.meta`)**

- Côté jeu :
  - `Core/ConnectAnimations/Flags/IAnimationFlag.cs`, `ITimedFlag.cs`, `IFrameFlag.cs`
  - `Core/ConnectAnimations/TimeWindow.cs`
  - `Gameplay/ConnectAnimations/AnimationContext.cs`
  - `Gameplay/ConnectAnimations/Runtime/AnimationRunner.cs`
  - `Gameplay/Animations/ActionAnimator.cs`
- Côté package :
  - `Core/AnimationData.cs`
  - `Flags/HitboxFlag.cs` et `Handlers/HitboxFlagHandler.cs` (tes fichiers de test)

**Prefabs** : dans `UnityRobot`, `EnemyTemplate`, `CampfirePilgrim` et `RoadPilgrim`, le GUID du script `ActionAnimator` passe de `f6f1b2e600d432c488283da32b850049` (celui du jeu) à `019263568aec47849a2c8ba07b03b83b` (celui du package). Les deux classes sont identiques, donc les valeurs sérialisées restent.

**La Tool** : les 10 fichiers de `Editor/Tools/AnimationConnector/` sont entourés de `#if false` … `#endif`.

**Le générateur** : il faut recompiler la DLL dans Rider, Unity fermé, puis remplacer `Analyzers/AnimationConnectorGenerator.dll` comme la dernière fois. L'ancienne DLL génère `Register<Flag>(new Handler())`, qui ne compile plus avec le nouveau registre.

## Diff

```diff
diff -ru --strip-trailing-cr orig/Package/AnimationRunner.cs new/Package/AnimationRunner.cs
--- Package/AnimationRunner.cs	2026-12-22 14:29:34.955545873 +0000
+++ Package/AnimationRunner.cs	2026-12-22 14:31:33.502469260 +0000
@@ -1,51 +1,68 @@
 using System;
 using System.Collections.Generic;
 using UnityEngine;
+using Object = UnityEngine.Object;
 
 namespace AnimationConnector
 {
-    // Plays an AnimationData and gives the clip time to the handlers of its flags: each handler turns it into
+    // Plays an IAnimationData and gives the clip time to the handlers of its flags: each handler turns it into
     // enter / tick / exit from its own flag's Window. The runner knows no kind of flag and keeps no state per flag.
+    // Each runner has its own handlers (one per flag type): its owner gets them with GetHandler to plug its reactions.
     // The owner ticks it from its own LateUpdate.
     public class AnimationRunner : IAnimationRunner
     {
-        public event Action<IReadOnlyList<FlagBinding>> OnFlagBounds;
-        
         private readonly ActionAnimator actionAnimator;
-        private readonly object owner;
 
-        public AnimationData Current => current;
+        // This runner's handlers by flag type, created the first time they are needed (null: the flag has none)
+        private readonly Dictionary<Type, IFlagHandler> handlers = new();
 
-        private AnimationData current;
+        // The flags of the current action with their handler, filled at Play
+        private readonly List<FlagBinding> bindings = new();
+
+        public IAnimationData Current => current;
+
+        private IAnimationData current;
         private int playID = -1;
         private float time = -1f;          // last evaluated clip time (-1: nothing evaluated yet)
+        private float playSeconds;         // real duration of one play of the current action
+        private float startTime;           // Time.time when the current action started
 
-        // The flags of the current action with their handler, filled at Play. Only grows: no allocation once warm
-        private readonly List<FlagBinding> bindings = new();
-
-        public AnimationRunner(ActionAnimator actionAnimator, object owner)
+        public AnimationRunner(ActionAnimator actionAnimator)
         {
             this.actionAnimator = actionAnimator;
-            this.owner = owner;
         }
 
-        public void Play(AnimationData data)
+        // This runner's handler of that type, to plug the owner's reactions (hits, displacements...).
+        // Null if it is not a registered handler (its assembly doesn't reference the package, or the generator didn't run)
+        public THandler GetHandler<THandler>() where THandler : class, IFlagHandler
+        {
+            if (FlagHandlerRegistry.TryGetFlagType(typeof(THandler), out Type flagType))
+                return GetOrCreateHandler(flagType) as THandler;
+
+            Debug.LogError($"[AnimationRunner] '{typeof(THandler).Name}' is not a registered flag handler.");
+            return null;
+        }
+
+        public void Play(IAnimationData data)
         {
             // The previous action is interrupted: its open flags are closed first (the new clip replaces its animation)
             Close(false);
 
             if (data == null || data.AnimationClip == null)
             {
-                Debug.LogError($"[AnimationRunner] '{(data != null ? data.name : "null")}' has no animation clip.", data);
+                Object context = data as Object;
+                Debug.LogError($"[AnimationRunner] '{(context != null ? context.name : "null")}' has no animation clip.", context);
                 return;
             }
 
-            int id = actionAnimator.Play(data.AnimationClip, duration: data.AnimationClip.length);
+            int id = actionAnimator.Play(data.AnimationClip, duration: data.PlaySeconds, loop: data.IsLooping);
             if (id < 0)
                 return;
 
             current = data;
             playID = id;
+            playSeconds = data.PlaySeconds;
+            startTime = Time.time;
             time = -1f;
             Bind(data.Flags);
 
@@ -100,23 +117,33 @@
 
         // ---------------------------------------------------------------- internals
 
-        // Looks up the handler of each flag once per action, not every tick
+        private IFlagHandler GetOrCreateHandler(Type flagType)
+        {
+            if (handlers.TryGetValue(flagType, out IFlagHandler handler))
+                return handler;
+
+            // A flag without handler is remembered too (null): no registry lookup the next time
+            FlagHandlerRegistry.TryCreate(flagType, out handler);
+            handlers.Add(flagType, handler);
+            return handler;
+        }
+
+        // Pairs each flag of the action with this runner's handler of its type, once per action, not every tick
         private void Bind(ReadOnlySpan<IConnectorFlag> flags)
         {
+            bindings.Clear();
+
             for (int i = 0; i < flags.Length; i++)
             {
                 IConnectorFlag flag = flags[i];
-                IFlagHandler handler = flag != null && FlagHandlerRegistry.TryGet(flag.GetType(), out IFlagHandler found) ? found : null;
-                bindings.Add(new FlagBinding(flag, handler));
+                bindings.Add(new FlagBinding(flag, flag != null ? GetOrCreateHandler(flag.GetType()) : null));
             }
-            
-            OnFlagBounds?.Invoke(bindings);
         }
 
         private void Evaluate(float now)
         {
             int evaluatingID = playID;
-            var context = new FlagContext(this, owner, now, time, current.AnimationClip.length);
+            var context = new FlagContext(this, playID, now, time, playSeconds, Time.time - startTime);
 
             for (int i = 0; i < bindings.Count; i++)
             {
@@ -158,7 +185,7 @@
         private bool CloseFlags()
         {
             int closingID = playID;
-            var context = new FlagContext(this, owner, time, time, current.AnimationClip.length);
+            var context = new FlagContext(this, playID, time, time, playSeconds, Time.time - startTime);
 
             for (int i = 0; i < bindings.Count; i++)
             {
diff -ru --strip-trailing-cr orig/Package/FlagContext.cs new/Package/FlagContext.cs
--- Package/FlagContext.cs	2026-12-22 14:29:34.957443023 +0000
+++ Package/FlagContext.cs	2026-12-22 14:31:33.502332341 +0000
@@ -3,19 +3,22 @@
     // What a handler knows when it is called
     public readonly struct FlagContext
     {
-        public readonly IAnimationRunner runner;   // to start another action from a handler (combo, dash chain...)
-        public readonly object owner;              // who plays: the game's handlers turn it into what they need
+        public readonly IAnimationRunner runner;   // the runner playing: its current action, or start another one
+        public readonly int playID;                // this play of the action: changes on every Play, even of the same data
         public readonly float time;                // normalized clip time now [0, 1]
         public readonly float previousTime;        // at the previous tick (-1 before the first one)
-        public readonly float playSeconds;         // length of the action in seconds (a window's duration = width * playSeconds)
+        public readonly float playSeconds;         // real duration of one play of the clip in seconds
+        public readonly float elapsed;             // seconds since this play started (keeps counting across loops)
 
-        public FlagContext(IAnimationRunner runner, object owner, float time, float previousTime, float playSeconds)
+        public FlagContext(IAnimationRunner runner, int playID, float time, float previousTime, float playSeconds,
+            float elapsed)
         {
             this.runner = runner;
-            this.owner = owner;
+            this.playID = playID;
             this.time = time;
             this.previousTime = previousTime;
             this.playSeconds = playSeconds;
+            this.elapsed = elapsed;
         }
     }
 }
diff -ru --strip-trailing-cr orig/Package/FlagHandlerGenerator.cs new/Package/FlagHandlerGenerator.cs
--- Package/FlagHandlerGenerator.cs	2026-12-22 14:29:34.955598017 +0000
+++ Package/FlagHandlerGenerator.cs	2026-12-22 14:31:33.503252891 +0000
@@ -35,6 +35,15 @@
         defaultSeverity: DiagnosticSeverity.Error,
         isEnabledByDefault: true);
 
+    private static readonly DiagnosticDescriptor NOT_CLASS_RULE = new(
+        id: "ACF004",
+        title: "Flag handler must be a class",
+        messageFormat:
+        "'{0}' implements IFlagHandler but is a struct: each AnimationRunner creates its own handler, it must be a class",
+        category: CATEGORY,
+        defaultSeverity: DiagnosticSeverity.Error,
+        isEnabledByDefault: true);
+
     private static readonly DiagnosticDescriptor DUPLICATE_FLAG_RULE = new(
         id: "ACF003",
         title: "One handler per flag type",
@@ -107,6 +116,8 @@
             DiagnosticDescriptor error = null;
             if (!IsReachable(type))
                 error = NOT_REACHABLE_RULE;
+            else if (type.IsValueType)
+                error = NOT_CLASS_RULE;
             else if (!IsConstructible(type))
                 error = NOT_CONSTRUCTIBLE_RULE;
 
@@ -143,15 +154,12 @@
         return true;
     }
 
-    // A struct always has its parameterless constructor; a class needs an accessible one
+    // The generated factory calls its parameterless constructor: it must be accessible
     private static bool IsConstructible(INamedTypeSymbol type)
     {
         if (type.IsStatic)
             return false;
 
-        if (type.IsValueType)
-            return true;
-
         foreach (IMethodSymbol constructor in type.InstanceConstructors)
         {
             if (constructor.Parameters.Length != 0)
@@ -229,14 +237,14 @@
         sb.AppendLine("{");
         sb.AppendLine($"    internal static class {className}");
         sb.AppendLine("    {");
-        sb.AppendLine("        // Before any scene: every handler is known when the first AnimationRunner plays");
+        sb.AppendLine("        // Before any scene: every runner can create its own handlers from its first Play");
         sb.AppendLine(
             "        [global::UnityEngine.RuntimeInitializeOnLoadMethod(global::UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]");
         sb.AppendLine("        private static void Register()");
         sb.AppendLine("        {");
 
         foreach (HandlerModel handler in registered)
-            sb.AppendLine($"            {REGISTRY}.Register<{handler.FlagName}>(new {handler.HandlerName}());");
+            sb.AppendLine($"            {REGISTRY}.Register<{handler.FlagName}, {handler.HandlerName}>(static () => new {handler.HandlerName}());");
 
         sb.AppendLine("        }");
         sb.AppendLine("    }");
diff -ru --strip-trailing-cr orig/Package/FlagHandlerRegistry.cs new/Package/FlagHandlerRegistry.cs
--- Package/FlagHandlerRegistry.cs	2026-12-22 14:29:34.955574505 +0000
+++ Package/FlagHandlerRegistry.cs	2026-12-22 14:31:33.502405465 +0000
@@ -3,14 +3,35 @@
 
 namespace AnimationConnector
 {
+    // Every flag handler of the project, registered by the generated code before any scene. It only knows how to
+    // create them: each AnimationRunner creates its own instances, so a handler can keep state for its runner
     public static class FlagHandlerRegistry
     {
-        private static readonly Dictionary<Type, IFlagHandler> handlers = new();
+        private static readonly Dictionary<Type, Func<IFlagHandler>> factories = new();   // flag type -> its handler's creation
+        private static readonly Dictionary<Type, Type> flagTypes = new();                  // handler type -> the flag type it handles
 
-        public static void Register<TFlag>(IFlagHandler<TFlag> handler) where TFlag : IConnectorFlag 
-            => handlers[typeof(TFlag)] = handler;
-        
-        public static bool TryGet(Type type, out IFlagHandler handler)
-            => handlers.TryGetValue(type, out handler);
+        public static void Register<TFlag, THandler>(Func<THandler> create)
+            where TFlag : IConnectorFlag
+            where THandler : class, IFlagHandler<TFlag>
+        {
+            factories[typeof(TFlag)] = create;
+            flagTypes[typeof(THandler)] = typeof(TFlag);
+        }
+
+        // A new handler for this flag type (false: no handler, the flag is only read)
+        public static bool TryCreate(Type flagType, out IFlagHandler handler)
+        {
+            if (factories.TryGetValue(flagType, out Func<IFlagHandler> create))
+            {
+                handler = create();
+                return true;
+            }
+
+            handler = null;
+            return false;
+        }
+
+        public static bool TryGetFlagType(Type handlerType, out Type flagType)
+            => flagTypes.TryGetValue(handlerType, out flagType);
     }
-}
\ No newline at end of file
+}
Only in new/Package: IAnimationData.cs
diff -ru --strip-trailing-cr orig/Package/IAnimationRunner.cs new/Package/IAnimationRunner.cs
--- Package/IAnimationRunner.cs	2026-12-22 14:29:34.957536175 +0000
+++ Package/IAnimationRunner.cs	2026-12-22 14:31:33.502350774 +0000
@@ -2,12 +2,15 @@
 {
     public interface IAnimationRunner
     {
-        AnimationData Current { get; }
+        IAnimationData Current { get; }
         public bool IsRunning => Current != null;
 
-        public void Play(AnimationData data);
+        public void Play(IAnimationData data);
         void LateUpdate();
         void End();
         public bool TryGetFlag<TFlag>(out TFlag flag) where TFlag : IConnectorFlag;
+
+        // This runner's own handler of that type, to plug the owner's reactions (hits, displacements...)
+        THandler GetHandler<THandler>() where THandler : class, IFlagHandler;
     }
 }
diff -ru --strip-trailing-cr orig/Package/IFrameFlag.cs new/Package/IFrameFlag.cs
--- Package/IFrameFlag.cs	2026-12-22 14:29:34.957367324 +0000
+++ Package/IFrameFlag.cs	2026-12-22 14:31:33.502280424 +0000
@@ -1,11 +1,11 @@
-using UnityEngine;
-
 namespace AnimationConnector
 {
+    // A flag that happens on a single moment of the clip (a sound, a VFX...): an instant window
     public interface IFrameFlag : IConnectorFlag
     {
-        int Frame { get; }
-        
-        TimeWindow IConnectorFlag.Window => new TimeWindow(Frame, Frame);
+        // Normalized time of the clip [0, 1], like the windows
+        float Frame { get; }
+
+        TimeWindow IConnectorFlag.Window => TimeWindow.At(Frame);
     }
-}
\ No newline at end of file
+}
diff -ru --strip-trailing-cr orig/Scripts/Core/ConnectAnimations/AnimationData.cs new/Scripts/Core/ConnectAnimations/AnimationData.cs
--- Scripts/Core/ConnectAnimations/AnimationData.cs	2026-12-22 14:29:34.950840045 +0000
+++ Scripts/Core/ConnectAnimations/AnimationData.cs	2026-12-22 14:31:33.503381278 +0000
@@ -2,24 +2,26 @@
 using Sirenix.OdinInspector;
 using UnityEngine;
 using PFE.Core.Databases;
+using AnimationConnector;
 
 namespace PFE.Core.ConnectAnimations
 {
-    // Data synchronised with an animation clip: one list of flags, timed ones (Hitbox, Combo, Displacement...)
-    // over its normalized time, the others (LoopAnimation, ChargeUp...) for the whole action.
+    // Data synchronised with an animation clip, played by the AnimationRunner of the AnimationConnector package.
+    // Each flag is active during its Window: a part of the clip (Hitbox, Combo, Displacement...), an instant
+    // (SfxLauncher) or the whole action by default (LoopAnimation, ChargeUp...).
     // The clip is played directly (ActionAnimator), it doesn't need any state in the Animator.
-    public abstract class AnimationData : GameDatabaseObject
+    public abstract class AnimationData : GameDatabaseObject, IAnimationData
     {
         [field: SerializeField, BoxGroup("Animation")]
         public AnimationClip AnimationClip { get; private set; }
 
         [SerializeReference, BoxGroup("Flags")]
-        private IAnimationFlag[] flags = Array.Empty<IAnimationFlag>();
+        private IConnectorFlag[] flags = Array.Empty<IConnectorFlag>();
 
-        public ReadOnlySpan<IAnimationFlag> Flags => flags;
+        public ReadOnlySpan<IConnectorFlag> Flags => flags;
 
-        // True if the data has a flag of this type (timed or not); gives the first one back to read its values
-        public bool TryGetFlag<TFlag>(out TFlag flag) where TFlag : IAnimationFlag
+        // True if the data has a flag of this type (whatever its window); gives the first one back to read its values
+        public bool TryGetFlag<TFlag>(out TFlag flag) where TFlag : IConnectorFlag
         {
             for (int i = 0; i < flags.Length; i++)
             {
@@ -39,5 +41,8 @@
 
         // Real duration of the animation in seconds: PlayDuration, or the clip length
         public float PlaySeconds => PlayDuration > 0f ? PlayDuration : AnimationClip != null ? AnimationClip.length : 0f;
+
+        // LoopAnimation flag: the clip starts again each time it ends
+        public bool IsLooping => TryGetFlag(out LoopAnimation _);
     }
 }
diff -ru --strip-trailing-cr orig/Scripts/Core/ConnectAnimations/Flags/ChargeOnHit.cs new/Scripts/Core/ConnectAnimations/Flags/ChargeOnHit.cs
--- Scripts/Core/ConnectAnimations/Flags/ChargeOnHit.cs	2026-12-22 14:29:34.950260154 +0000
+++ Scripts/Core/ConnectAnimations/Flags/ChargeOnHit.cs	2026-12-22 14:31:33.503447156 +0000
@@ -1,13 +1,14 @@
 using System;
 using UnityEngine;
 using PFE.Core.Fight.Charges;
+using AnimationConnector;
 
 namespace PFE.Core.ConnectAnimations
 {
     // Read by the owner when the action hits: the owner goes straight into this charge level, without charging,
     // and its Release comes out on the next release of the input (dash chain: a dash that hits makes the next one charged)
     [Serializable]
-    public struct ChargeOnHit : IAnimationFlag
+    public struct ChargeOnHit : IConnectorFlag
     {
         [field: SerializeField]
         public ChargeData Charge { get; private set; }
diff -ru --strip-trailing-cr orig/Scripts/Core/ConnectAnimations/Flags/ChargeTime.cs new/Scripts/Core/ConnectAnimations/Flags/ChargeTime.cs
--- Scripts/Core/ConnectAnimations/Flags/ChargeTime.cs	2026-12-22 14:29:34.950365950 +0000
+++ Scripts/Core/ConnectAnimations/Flags/ChargeTime.cs	2026-12-22 14:31:33.504249474 +0000
@@ -1,12 +1,13 @@
 using System;
 using UnityEngine;
+using AnimationConnector;
 
 namespace PFE.Core.ConnectAnimations
 {
-    // Read by the AnimationRunner while a ChargeData plays: after Duration seconds, its Next level takes its place
+    // ChargeTimeHandler, while a ChargeData plays: after Duration seconds, its Next level takes its place
     // (useless on the last level)
     [Serializable]
-    public struct ChargeTime : IAnimationFlag
+    public struct ChargeTime : IConnectorFlag
     {
         [field: SerializeField, Min(0f)]
         public float Duration { get; private set; }
diff -ru --strip-trailing-cr orig/Scripts/Core/ConnectAnimations/Flags/ChargeUp.cs new/Scripts/Core/ConnectAnimations/Flags/ChargeUp.cs
--- Scripts/Core/ConnectAnimations/Flags/ChargeUp.cs	2026-12-22 14:29:34.950197930 +0000
+++ Scripts/Core/ConnectAnimations/Flags/ChargeUp.cs	2026-12-22 14:31:33.504354822 +0000
@@ -1,13 +1,14 @@
 using System;
 using UnityEngine;
 using PFE.Core.Fight.Charges;
+using AnimationConnector;
 
 namespace PFE.Core.ConnectAnimations
 {
-    // Read by AnimationRunner.TryBeginCharge: the action can be charged, starting with this level.
+    // Read by the owner when it starts charging the action: it can be charged, starting with this level.
     // On release, the Release of the level playing comes out (none: the owner plays the action itself).
     [Serializable]
-    public struct ChargeUp : IAnimationFlag
+    public struct ChargeUp : IConnectorFlag
     {
         [field: SerializeField]
         public ChargeData Charge { get; private set; }
diff -ru --strip-trailing-cr orig/Scripts/Core/ConnectAnimations/Flags/Combo.cs new/Scripts/Core/ConnectAnimations/Flags/Combo.cs
--- Scripts/Core/ConnectAnimations/Flags/Combo.cs	2026-12-22 14:29:34.950427410 +0000
+++ Scripts/Core/ConnectAnimations/Flags/Combo.cs	2026-12-22 14:31:33.503889104 +0000
@@ -1,12 +1,13 @@
 using System;
 using UnityEngine;
 using PFE.Core.Fight;
+using AnimationConnector;
 
 namespace PFE.Core.ConnectAnimations
 {
     // While its window is open, an attack request chains into NextAttack
     [Serializable]
-    public struct Combo : ITimedFlag
+    public struct Combo : IConnectorFlag
     {
         [field: SerializeField]
         public TimeWindow Window { get; private set; }
diff -ru --strip-trailing-cr orig/Scripts/Core/ConnectAnimations/Flags/Displacement.cs new/Scripts/Core/ConnectAnimations/Flags/Displacement.cs
--- Scripts/Core/ConnectAnimations/Flags/Displacement.cs	2026-12-22 14:29:34.950632382 +0000
+++ Scripts/Core/ConnectAnimations/Flags/Displacement.cs	2026-12-22 14:31:33.503957315 +0000
@@ -1,12 +1,13 @@
 using System;
 using UnityEngine;
+using AnimationConnector;
 
 namespace PFE.Core.ConnectAnimations
 {
     // Moves the owner while its window lasts: Distance meters along where it faces when the window opens.
     // ProgressOverWindow: X range stretched over the window, Y = part of Distance travelled (last key = 100%).
     [Serializable]
-    public struct Displacement : ITimedFlag
+    public struct Displacement : IConnectorFlag
     {
         [field: SerializeField]
         public TimeWindow Window { get; private set; }
diff -ru --strip-trailing-cr orig/Scripts/Core/ConnectAnimations/Flags/Hitbox.cs new/Scripts/Core/ConnectAnimations/Flags/Hitbox.cs
--- Scripts/Core/ConnectAnimations/Flags/Hitbox.cs	2026-12-22 14:29:34.950492121 +0000
+++ Scripts/Core/ConnectAnimations/Flags/Hitbox.cs	2026-12-22 14:31:33.504009335 +0000
@@ -1,13 +1,14 @@
 using System;
 using Sirenix.OdinInspector;
 using UnityEngine;
+using AnimationConnector;
 
 namespace PFE.Core.ConnectAnimations
 {
     // Detection volume on a bone (Anchor) while its window is open: every IDamageable it touches is handed
     // once per action to the owner's hit callback (HitboxHit)
     [Serializable]
-    public struct Hitbox : ITimedFlag
+    public struct Hitbox : IConnectorFlag
     {
         [field: SerializeField]
         public TimeWindow Window { get; private set; }
diff -ru --strip-trailing-cr orig/Scripts/Core/ConnectAnimations/Flags/LoopAnimation.cs new/Scripts/Core/ConnectAnimations/Flags/LoopAnimation.cs
--- Scripts/Core/ConnectAnimations/Flags/LoopAnimation.cs	2026-12-22 14:29:34.950570611 +0000
+++ Scripts/Core/ConnectAnimations/Flags/LoopAnimation.cs	2026-12-22 14:31:33.504456655 +0000
@@ -1,11 +1,12 @@
 using System;
+using AnimationConnector;
 
 namespace PFE.Core.ConnectAnimations
 {
-    // Read by the AnimationRunner when the action begins: the clip starts again from the beginning each time it
+    // Read through AnimationData.IsLooping when the action begins: the clip starts again from the beginning each time it
     // finishes, the action only ends when something stops it (e.g. the release of a charge)
     [Serializable]
-    public struct LoopAnimation : IAnimationFlag
+    public struct LoopAnimation : IConnectorFlag
     {
     }
 }
diff -ru --strip-trailing-cr orig/Scripts/Core/ConnectAnimations/Flags/MovementLock.cs new/Scripts/Core/ConnectAnimations/Flags/MovementLock.cs
--- Scripts/Core/ConnectAnimations/Flags/MovementLock.cs	2026-12-22 14:29:34.950758519 +0000
+++ Scripts/Core/ConnectAnimations/Flags/MovementLock.cs	2026-12-22 14:31:33.504036264 +0000
@@ -1,11 +1,12 @@
 using System;
 using UnityEngine;
+using AnimationConnector;
 
 namespace PFE.Core.ConnectAnimations
 {
     // No movement while its window is open (0 to 1 = the whole action)
     [Serializable]
-    public struct MovementLock : ITimedFlag
+    public struct MovementLock : IConnectorFlag
     {
         [field: SerializeField]
         public TimeWindow Window { get; private set; }
diff -ru --strip-trailing-cr orig/Scripts/Core/ConnectAnimations/Flags/SfxLauncher.cs new/Scripts/Core/ConnectAnimations/Flags/SfxLauncher.cs
--- Scripts/Core/ConnectAnimations/Flags/SfxLauncher.cs	2026-12-22 14:29:34.950696681 +0000
+++ Scripts/Core/ConnectAnimations/Flags/SfxLauncher.cs	2026-12-22 14:31:33.504528904 +0000
@@ -1,10 +1,11 @@
 ﻿using System;
 using Ami.BroAudio;
-using Sirenix.OdinInspector.Editor;
 using UnityEngine;
+using AnimationConnector;
 
 namespace PFE.Core.ConnectAnimations
 {
+    // Plays its sound once, when the clip crosses its launch frame (SfxLauncherHandler)
     [Serializable]
     public struct SfxLauncher : IFrameFlag
     {
@@ -14,5 +15,7 @@
         [field: SerializeField]
         public SoundID Clip { get; private set; }
 
+        public float Frame => Event.LaunchFrame;
+
     }
 }
\ No newline at end of file
Only in new/Scripts/Gameplay/ConnectAnimations: Handlers
Only in orig/Scripts/Gameplay/ConnectAnimations/Runtime: AnimationRunner.cs
diff -ru --strip-trailing-cr orig/Scripts/Gameplay/ConnectAnimations/Runtime/HitboxHit.cs new/Scripts/Gameplay/ConnectAnimations/Runtime/HitboxHit.cs
--- Scripts/Gameplay/ConnectAnimations/Runtime/HitboxHit.cs	2026-12-22 14:29:34.959402213 +0000
+++ Scripts/Gameplay/ConnectAnimations/Runtime/HitboxHit.cs	2026-12-22 14:31:33.504610712 +0000
@@ -1,4 +1,5 @@
 ﻿using UnityEngine;
+using AnimationConnector;
 using PFE.Core.ConnectAnimations;
 
 namespace PFE.Gameplay.ConnectAnimations
@@ -10,16 +11,18 @@
         public readonly Collider collider;
         public readonly Hitbox hitbox;
         public readonly Vector3 hitboxCenter;   // World position of the hitbox when it touched
+        public readonly IAnimationData action;  // The action that hit (what its runner was playing when it touched)
 
         // Root position of the target (its component), the touched collider otherwise
         public Vector3 TargetPosition => target is Component component ? component.transform.position : collider.transform.position;
 
-        public HitboxHit(IDamageable target, Collider collider, in Hitbox hitbox, Vector3 hitboxCenter)
+        public HitboxHit(IDamageable target, Collider collider, in Hitbox hitbox, Vector3 hitboxCenter, IAnimationData action)
         {
             this.target = target;
             this.collider = collider;
             this.hitbox = hitbox;
             this.hitboxCenter = hitboxCenter;
+            this.action = action;
         }
     }
 
diff -ru --strip-trailing-cr orig/Scripts/Gameplay/Npcs/Runtime/IRuntimeNpc.cs new/Scripts/Gameplay/Npcs/Runtime/IRuntimeNpc.cs
--- Scripts/Gameplay/Npcs/Runtime/IRuntimeNpc.cs	2026-12-22 14:29:34.951428602 +0000
+++ Scripts/Gameplay/Npcs/Runtime/IRuntimeNpc.cs	2026-12-22 14:31:33.504789485 +0000
@@ -1,6 +1,7 @@
 ﻿
 
 using UnityEngine.AI;
+using AnimationConnector;
 using PFE.Gameplay.ConnectAnimations;
 
 namespace PFE.Gameplay.Npcs
@@ -9,7 +10,7 @@
     {
         public NavMeshAgent NavMeshAgent { get; }
         public bool IsKnockedBack { get; }
-        public AnimationRunner AnimationRunner { get; }
+        public IAnimationRunner AnimationRunner { get; }
         public void ApplyKnockback(in KnockbackRequest request);
         public void SetFocusTarget(bool active);
     }
diff -ru --strip-trailing-cr orig/Scripts/Gameplay/Npcs/Runtime/RuntimeNpc.Animation.cs new/Scripts/Gameplay/Npcs/Runtime/RuntimeNpc.Animation.cs
--- Scripts/Gameplay/Npcs/Runtime/RuntimeNpc.Animation.cs	2026-12-22 14:29:34.951658308 +0000
+++ Scripts/Gameplay/Npcs/Runtime/RuntimeNpc.Animation.cs	2026-12-22 14:31:33.505107942 +0000
@@ -3,7 +3,7 @@
 using PFE.Core.GameControllers;
 using Sirenix.OdinInspector;
 using UnityEngine;
-using PFE.Gameplay.Animations;
+using AnimationConnector;
 using PFE.Gameplay.BulletTimes;
 
 namespace PFE.Gameplay.Npcs
diff -ru --strip-trailing-cr orig/Scripts/Gameplay/Npcs/Runtime/RuntimeNpc.KnockBack.cs new/Scripts/Gameplay/Npcs/Runtime/RuntimeNpc.KnockBack.cs
--- Scripts/Gameplay/Npcs/Runtime/RuntimeNpc.KnockBack.cs	2026-12-22 14:29:34.951593187 +0000
+++ Scripts/Gameplay/Npcs/Runtime/RuntimeNpc.KnockBack.cs	2026-12-22 14:31:33.505032494 +0000
@@ -58,7 +58,7 @@
 
             // Replaces the current attack; its animation lasts as long as the curve (PlayDuration),
             // a new hit restarts both
-            AnimationRunner?.Begin(pushback);
+            AnimationRunner?.Play(pushback);
 
             NavMeshAgent.ResetPath();
             NavMeshAgent.velocity = Vector3.zero;
diff -ru --strip-trailing-cr orig/Scripts/Gameplay/Npcs/Runtime/RuntimeNpc.cs new/Scripts/Gameplay/Npcs/Runtime/RuntimeNpc.cs
--- Scripts/Gameplay/Npcs/Runtime/RuntimeNpc.cs	2026-12-22 14:29:34.951521839 +0000
+++ Scripts/Gameplay/Npcs/Runtime/RuntimeNpc.cs	2026-12-22 14:31:33.504945530 +0000
@@ -1,4 +1,5 @@
-﻿using CustomECS;
+﻿using AnimationConnector;
+using CustomECS;
 using PFE.Core.ConnectAnimations;
 using PFE.Core.Fight.Competences;
 using PrimeTween;
@@ -7,6 +8,7 @@
 using UnityEngine;
 using UnityEngine.AI;
 using PFE.Gameplay.ConnectAnimations;
+using PFE.Gameplay.ConnectAnimations.Handlers;
 using PFE.Gameplay.CrossRoadGameModes;
 using PFE.Gameplay.Entities;
 using PFE.Gameplay.Interactions;
@@ -36,7 +38,7 @@
         [field: SerializeField] 
         public Transform DebugFocusModeUI { get; private set; }
         
-        public virtual AnimationRunner AnimationRunner { get; protected set;}
+        public virtual IAnimationRunner AnimationRunner { get; protected set;}
         
         public void SetFocusTarget(bool active) => DebugFocusModeUI.gameObject.SetActive(active);
 
@@ -77,8 +79,15 @@
             behaviorGraphAgent.SetVariableValue(BEHAVIOR_SELF_NPC, this);
             behaviorGraphAgent.SetVariableValue(BEHAVIOR_ATTACK_DATA, npcTagComponent.npcData.AttackData);
             
-            var attackContext = new AnimationContext(ActionAnimator, hitboxAnchors, this, hitMask, OnAttackHit);
-            AnimationRunner = new AnimationRunner(attackContext);
+            AnimationRunner = new AnimationRunner(ActionAnimator);
+
+            // Its actions hit through its hitboxes: every hit goes to OnAttackHit
+            HitboxHandler hitboxes = AnimationRunner.GetHandler<HitboxHandler>();
+            if (hitboxes != null)
+            {
+                hitboxes.Setup(hitboxAnchors, this, hitMask);
+                hitboxes.OnHit += OnAttackHit;
+            }
         }
         
         public virtual void Unbind()
@@ -126,7 +135,7 @@
             if(Address.TryGetComponent<AIMovementComponent>(out var aiMovementComponent))
                 behaviorGraphAgent.SetVariableValue(BEHAVIOR_TARGET_POSITION, aiMovementComponent.TargetPosition);
 
-            AnimationRunner?.LateTick();
+            AnimationRunner?.LateUpdate();
         }
         
         // The body leaves with its area: its entity leaves the World with it, so no ghost stays in the queries
@@ -163,7 +172,7 @@
         //c'est le INVOKE qui le lance (dans CCC)
         protected virtual void LaunchCapacity(CompetenceData data)
         {
-            AnimationRunner.Begin(data, OnAttackHit);
+            AnimationRunner.Play(data);
             Debug.Log("Launching capacity");
         }
         
@@ -176,7 +185,7 @@
             bool isLocked = 
                 !IsKnockedBack 
                 && AnimationRunner != null 
-                && AnimationRunner.Has<MovementLock>(out _);
+                && AnimationRunner.TryGetFlag<MovementLock>(out _);
             
             NavMeshAgent.isStopped = isLocked;
 
diff -ru --strip-trailing-cr orig/Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Animation.cs new/Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Animation.cs
--- Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Animation.cs	2026-12-22 14:29:34.952230154 +0000
+++ Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Animation.cs	2026-12-22 14:31:33.505600561 +0000
@@ -4,7 +4,7 @@
 using Sirenix.OdinInspector;
 using TraversalPro;
 using UnityEngine;
-using PFE.Gameplay.Animations;
+using AnimationConnector;
 using PFE.Gameplay.BulletTimes;
 using PFE.Gameplay.Npcs;
 
diff -ru --strip-trailing-cr orig/Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Attack.cs new/Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Attack.cs
--- Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Attack.cs	2026-12-22 14:29:34.952032457 +0000
+++ Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Attack.cs	2026-12-22 14:31:33.505316606 +0000
@@ -1,10 +1,12 @@
 
 
+using AnimationConnector;
 using PFE.Core.Characters.Players;
 using Sirenix.OdinInspector;
 using UnityEngine;
 using PFE.Core.ConnectAnimations;
 using PFE.Core.Fight;
+using PFE.Core.Fight.Dashes;
 using PFE.Core.GameControllers;
 using PFE.Gameplay.ConnectAnimations;
 using PFE.Gameplay.BulletTimes;
@@ -20,7 +22,7 @@
         [SerializeField, BoxGroup("Attack")]
         private LayerMask hitMask;
 
-        private AnimationRunner animationRunner;
+        private IAnimationRunner animationRunner;
         
         private float attackRequestTime = float.NegativeInfinity;
         
@@ -46,17 +48,27 @@
             if (!animationRunner.IsRunning)
                 attack = data.BasicAttack;
             
-            else if (animationRunner.Has<Combo>(out var combo) 
+            else if (animationRunner.TryGetFlag<Combo>(out var combo) 
                      && combo.NextAttack != null)
                 attack = combo.NextAttack;
             
             else
                 return; // Keep the request buffered until the combo window opens or it expires
             
-            animationRunner.Begin(attack);
+            animationRunner.Play(attack);
             attackRequestTime = float.NegativeInfinity;
         }
 
+        // Every hit of the player's actions (HitboxHandler.OnHit): the dash has its own reaction, the rest hits
+        // the default way
+        private void OnHit(in HitboxHit hit)
+        {
+            if (hit.action is DashData)
+                OnDashHit(in hit);
+            else
+                OnDefaultHit(in hit);
+        }
+
         // What the player's attacks do to what they touch: pushed away from the player, base strength
         private void OnDefaultHit(in HitboxHit hit)
         {
diff -ru --strip-trailing-cr orig/Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Dash.cs new/Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Dash.cs
--- Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Dash.cs	2026-12-22 14:29:34.952094677 +0000
+++ Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Dash.cs	2026-12-22 14:31:33.505417800 +0000
@@ -2,6 +2,7 @@
 using UnityEngine;
 using PFE.Core.ConnectAnimations;
 using PFE.Gameplay.ConnectAnimations;
+using PFE.Core.Fight.Charges;
 using PFE.Core.Fight.Dashes;
 using PFE.Core.GameControllers;
 using PFE.Gameplay.BulletTimes;
@@ -17,16 +18,22 @@
         private int currentCombo;
         public bool IsDashing => animationRunner != null && animationRunner.Current is DashData;
 
+        // A charge level is playing (ChargeTimeHandler moves it on to the next one)
+        private bool IsCharging => animationRunner != null && animationRunner.Current is ChargeData;
+
         public void StartCharging()
         {
             if(currentCharge <= 0)
                 return;
             
-            if (animationRunner == null || animationRunner.IsCharging || !CanStartDash())
+            if (animationRunner == null || IsCharging || !CanStartDash())
                 return;
 
             EndCombo();
-            animationRunner.BeginCharge(Player.Data.DefaultDash);
+
+            // The dash says how it charges: its ChargeUp flag gives the first level
+            if (Player.Data.DefaultDash.TryGetFlag(out ChargeUp chargeUp) && chargeUp.Charge != null)
+                animationRunner.Play(chargeUp.Charge);
         }
 
         public void Dash()
@@ -34,7 +41,14 @@
             if(currentCharge <= 0)
                 return;
             
-            if (animationRunner == null || !animationRunner.TryReleaseCharge(out AnimationData released) || released == null)
+            // Releasing the input ends the charge: what its current level announces comes out
+            if (animationRunner == null || animationRunner.Current is not ChargeData level)
+                return;
+
+            animationRunner.End();
+
+            AnimationData released = level.Release;
+            if (released == null)
                 return;
 
             if (released is not DashData dash)
@@ -48,7 +62,7 @@
             if (characterMotor == null || !characterMotor.IsGrounded)
                 return;
             
-            animationRunner.Begin(dash, OnDashHit);
+            animationRunner.Play(dash);
             dashCooldown.Run();
             currentCharge--;
         }
@@ -79,15 +93,15 @@
                 return;
             }
             
-            AnimationData currentData = animationRunner.Current;
-            if (currentData == null || !currentData.TryGetFlag(out ChargeOnHit chargeOnHit) || chargeOnHit.Charge == null)
+            if (hit.action is not AnimationData hitAction
+                || !hitAction.TryGetFlag(out ChargeOnHit chargeOnHit) || chargeOnHit.Charge == null)
                 return;
 
             bulletTimePhase = new BulletTimePhase();
             currentCombo++;
             bulletTimePhase.RunAndForget();
             
-            animationRunner.BeginChargeAt(chargeOnHit.Charge);
+            animationRunner.Play(chargeOnHit.Charge);
         }
 
         public void EndCombo()
diff -ru --strip-trailing-cr orig/Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Displacement.cs new/Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Displacement.cs
--- Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Displacement.cs	2026-12-22 14:29:34.952160456 +0000
+++ Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.Displacement.cs	2026-12-22 14:31:33.505515429 +0000
@@ -1,5 +1,6 @@
 
 
+using AnimationConnector;
 using TraversalPro;
 using UnityEngine;
 using PFE.Core.Curves;
@@ -18,7 +19,7 @@
 
         public bool IsDisplaced { get; private set; }
 
-        private AnimationData displacementSource;      // Action that opened it: replaced by another one = stopped
+        private IAnimationData displacementSource;      // Action that opened it: replaced by another one = stopped
         private AnimationCurve displacementCurve;
         private Vector3 displacementDirection;
         private float displacementDistance;
@@ -27,12 +28,9 @@
         private float displacementElapsed;
         private bool isEndingDisplacement;          // The step right after hands the velocity back to the input
 
-        // AnimationContext.onWindowEnter: a Displacement window opens, the player moves where it faces
-        private void OnWindowEnter(ITimedFlag flag, float duration)
+        // DisplacementHandler.OnStarted: a Displacement window opens, the player moves where it faces
+        private void BeginDisplacement(in Displacement displacement, float duration)
         {
-            if (flag is not Displacement displacement)
-                return;
-
             float curveDuration = displacement.ProgressOverWindow.GetProgressDuration();
             if (curveDuration <= 0f || duration <= 0f || displacement.Distance <= 0f)
                 return;
diff -ru --strip-trailing-cr orig/Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.cs new/Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.cs
--- Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.cs	2026-12-22 14:29:34.951907268 +0000
+++ Scripts/Gameplay/Players/Default/Runtime/RuntimeDefaultPlayer.cs	2026-12-22 14:31:33.505222542 +0000
@@ -1,4 +1,5 @@
 using System;
+using AnimationConnector;
 using PFE.Core;
 using CustomECS;
 using Sirenix.OdinInspector;
@@ -8,6 +9,7 @@
 using PFE.Core.ConnectAnimations;
 using PFE.Core.GameControllers;
 using PFE.Gameplay.ConnectAnimations;
+using PFE.Gameplay.ConnectAnimations.Handlers;
 using PFE.Gameplay.BulletTimes;
 using PFE.Gameplay.CrossRoadGameModes;
 using PFE.Gameplay.Entities;
@@ -60,8 +62,19 @@
             InitializeAnimation();
             animationEvents.OnFootstepped += OnFootstep;
             
-            var context = new AnimationContext(actionAnimator, hitboxAnchors, this, hitMask, OnDefaultHit, OnWindowEnter);
-            animationRunner = new AnimationRunner(context);
+            animationRunner = new AnimationRunner(actionAnimator);
+
+            // What the player's actions do: hits (OnHit picks the reaction of the action), displacements
+            HitboxHandler hitboxes = animationRunner.GetHandler<HitboxHandler>();
+            if (hitboxes != null)
+            {
+                hitboxes.Setup(hitboxAnchors, this, hitMask);
+                hitboxes.OnHit += OnHit;
+            }
+
+            DisplacementHandler displacements = animationRunner.GetHandler<DisplacementHandler>();
+            if (displacements != null)
+                displacements.OnStarted += BeginDisplacement;
             
             InitializeFacing();
 
@@ -113,7 +126,7 @@
             if (animationRunner == null)
                 return;
 
-            animationRunner.LateTick();
+            animationRunner.LateUpdate();
             TryConsumeAttackRequest();
         }
 
@@ -156,7 +169,7 @@
 
         private void LockMovementDuringAttack(ICharacterMotor motor)
         {
-            if (animationRunner == null || !animationRunner.Has<MovementLock>(out _))
+            if (animationRunner == null || !animationRunner.TryGetFlag<MovementLock>(out _))
                 return;
             
             motor.MoveInput = Vector3.zero;
```

## Nouveaux fichiers

### Package/IAnimationData.cs
```csharp
using System;
using UnityEngine;

namespace AnimationConnector
{
    // What the runner plays. Implemented by the project's own data, whatever its base class (ScriptableObject,
    // database object...): the package never needs to know it
    public interface IAnimationData
    {
        AnimationClip AnimationClip { get; }
        ReadOnlySpan<IConnectorFlag> Flags { get; }

        // Real duration of one play in seconds: the clip length by default
        float PlaySeconds => AnimationClip != null ? AnimationClip.length : 0f;

        // The clip starts again each time it ends: the action only stops when something ends it
        bool IsLooping => false;
    }
}
```

### Scripts/Gameplay/ConnectAnimations/Handlers/ChargeTimeHandler.cs
```csharp
using AnimationConnector;
using PFE.Core.ConnectAnimations;
using PFE.Core.Fight.Charges;

namespace PFE.Gameplay.ConnectAnimations.Handlers
{
    // A charge level moves on to its Next level once its ChargeTime elapsed (its clip loops meanwhile)
    public sealed class ChargeTimeHandler : IFlagHandler<ChargeTime>
    {
        public void OnTick(ChargeTime flag, in FlagContext context)
        {
            if (context.elapsed < flag.Duration || context.runner.Current is not ChargeData level || level.Next == null)
                return;

            // The same charge goes on with its next level
            context.runner.Play(level.Next);
        }
    }
}
```

### Scripts/Gameplay/ConnectAnimations/Handlers/DisplacementHandler.cs
```csharp
using AnimationConnector;
using PFE.Core.ConnectAnimations;

namespace PFE.Gameplay.ConnectAnimations.Handlers
{
    // A Displacement window opens: the displacement and the real length of its window in seconds
    public delegate void DisplacementStarted(in Displacement displacement, float duration);

    // The Displacement flags of one runner: its owner plugs OnStarted to move
    public sealed class DisplacementHandler : IFlagHandler<Displacement>
    {
        public event DisplacementStarted OnStarted;

        public void OnEnter(Displacement flag, in FlagContext context)
        {
            TimeWindow window = flag.Window;
            OnStarted?.Invoke(in flag, (window.End - window.Start) * context.playSeconds);
        }
    }
}
```

### Scripts/Gameplay/ConnectAnimations/Handlers/HitboxHandler.cs
```csharp
using System.Collections.Generic;
using AnimationConnector;
using UnityEngine;
using PFE.Core.ConnectAnimations;

namespace PFE.Gameplay.ConnectAnimations.Handlers
{
    // The Hitbox flags of one runner: every tick inside their window, finds what they touch and hands each new
    // target to OnHit, once per play of an action. Its owner tells it where to look (Setup) and plugs OnHit.
    public sealed class HitboxHandler : IFlagHandler<Hitbox>
    {
        private const int MAX_COLLIDERS = 16;

        private readonly Collider[] overlapResults = new Collider[MAX_COLLIDERS];
        // Hits of one query, handed to OnHit once the detection is over
        private readonly HitboxHit[] hitBuffer = new HitboxHit[MAX_COLLIDERS];
        private readonly List<IDamageable> alreadyHit = new(MAX_COLLIDERS);

        private HitboxAnchors anchors;
        private IDamageable self;           // The owner itself, never hit by its own actions (can be null)
        private LayerMask hitMask;

        private int currentPlayID = -1;
        private int warnedPlayID = -1;
        private bool isDispatching;

        // Once per target and per play of an action (hit.action: the action that hit)
        public event HitboxHitHandler OnHit;

        // Where the hitboxes are (bones), who they never hit (the owner itself), what they can touch
        public void Setup(HitboxAnchors anchors, IDamageable self, LayerMask hitMask)
        {
            this.anchors = anchors;
            this.self = self;
            this.hitMask = hitMask;
        }

        // A window shorter than a tick is crossed without any OnTick: it is checked once when entered
        public void OnEnter(Hitbox flag, in FlagContext context)
        {
            if (!flag.Window.IsContains(context.time))
                Query(in flag, in context);
        }

        public void OnTick(Hitbox flag, in FlagContext context) => Query(in flag, in context);

        private void Query(in Hitbox hitbox, in FlagContext context)
        {
            // Called from a hit of this very query (its callback started another action): the new action's hitboxes
            // are checked on the next tick, the buffer is still being handed out
            if (isDispatching)
                return;

            // A new play: every target can be hit again. The loops of the same play keep the targets already hit
            if (context.playID != currentPlayID)
            {
                alreadyHit.Clear();
                currentPlayID = context.playID;
            }

            if (!TryGetAnchor(in hitbox, context.playID, out Transform anchor))
                return;

            HitboxMath.GetPose(anchor, hitbox, out Vector3 center, out Quaternion rotation);

            int count = hitbox.Shape switch
            {
                HitboxShape.Box => Physics.OverlapBoxNonAlloc(center, hitbox.Size * 0.5f, overlapResults, rotation, hitMask, QueryTriggerInteraction.Collide),
                HitboxShape.Sphere => Physics.OverlapSphereNonAlloc(center, hitbox.Size.x, overlapResults, hitMask, QueryTriggerInteraction.Collide),
                HitboxShape.Capsule => OverlapCapsule(center, rotation, hitbox.Size),
                _ => 0,
            };

            // Detection first, callbacks after: a callback may start another action (e.g. a dash chain), every target
            // of this hitbox still reaches OnHit with the action that hit it
            IAnimationData action = context.runner.Current;
            int hitCount = 0;
            for (int i = 0; i < count; i++)
            {
                Collider collider = overlapResults[i];
                IDamageable target = collider.GetComponentInParent<IDamageable>();
                if (target == null || ReferenceEquals(target, self) || alreadyHit.Contains(target))
                    continue;

                alreadyHit.Add(target);
                hitBuffer[hitCount++] = new HitboxHit(target, collider, in hitbox, center, action);
            }

            HitboxHitHandler onHit = OnHit;
            isDispatching = true;
            for (int i = 0; i < hitCount; i++)
                onHit?.Invoke(in hitBuffer[i]);
            isDispatching = false;
        }

        private bool TryGetAnchor(in Hitbox hitbox, int playID, out Transform anchor)
        {
            if (anchors != null && anchors.TryGet(hitbox.Anchor, out anchor) && anchor != null)
                return true;

            // Once per play: the window stays open for several ticks
            if (warnedPlayID != playID)
            {
                warnedPlayID = playID;
                Debug.LogError($"[HitboxHandler] No bone for anchor '{(hitbox.Anchor != null ? hitbox.Anchor.name : "none")}' on '{(anchors != null ? anchors.name : "no HitboxAnchors, Setup not called")}'.", anchors);
            }

            anchor = null;
            return false;
        }

        private int OverlapCapsule(Vector3 center, Quaternion rotation, Vector3 size)
        {
            HitboxMath.GetCapsule(center, rotation, size,
                out Vector3 point0, out Vector3 point1, out var radius);

            return Physics.OverlapCapsuleNonAlloc
                (point0, point1, radius, overlapResults, hitMask, QueryTriggerInteraction.Collide);
        }
    }
}
```

### Scripts/Gameplay/ConnectAnimations/Handlers/SfxLauncherHandler.cs
```csharp
using AnimationConnector;
using PFE.Core.ConnectAnimations;
using PFE.Core.GameControllers;

namespace PFE.Gameplay.ConnectAnimations.Handlers
{
    // The sound plays once, when the clip crosses its launch frame
    public sealed class SfxLauncherHandler : IFlagHandler<SfxLauncher>
    {
        public void OnEnter(SfxLauncher flag, in FlagContext context) => GameController.SfxManager.PlaySfx(flag.Clip);
    }
}
```
