using System;
using Helteix.ChanneledProperties.Priorities;
using Helteix.Tools;
using Helteix.Tools.Phases;
using Helteix.Tools.Phases.Listeners;
using UnityEngine;
using PFE.Core;
using PFE.Core.GameControllers;
using PFE.Gameplay.CrossRoadGameModes.Phases.Generations;
using PFE.Gameplay.Areas;

namespace PFE.Gameplay.Generators
{
    public class AreaGenerator : MonoPhaseListener<GenerateAreaPhase>, IPhaseListener<GenerateTempArea>
    {
        [SerializeField]
        private Transform container;
        
        private AudioSource audioSource;

        protected override void OnEnable()
        {
            base.OnEnable();
            this.Register<GenerateTempArea>();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            this.Unregister<GenerateTempArea>();
        }

        //---------------------------------------------

        protected override void OnPhaseBegin(GenerateAreaPhase phase)
        {
            base.OnPhaseBegin(phase);

            Cleanup();
            
            Transform runtime = phase.areaData.AreaPrefab.InstantiatePrefab();
            runtime.transform.SetParent(container);

            var currentGlobalSound = phase.areaData.GlobalSfx;
            PriorityTags priority = GameMetricsSettings.Current.AreaPriority;
            
            GameController.MusicManager.AddMusic(currentGlobalSound, gameObject, (int)priority, phase.areaData.GlobalSfxVolume);

            if (!runtime.TryGetComponent(out IRuntimeArea runtimeArea))
                Debug.LogError($"[AreaGenerator] Area prefab '{phase.areaData.AreaPrefab.name}' has no RuntimeArena on its root.", runtime);
            
            phase.SetResult(runtimeArea);
        }

        private void Cleanup()
        {
            GameController.MusicManager.RemoveMusic(gameObject);
            container.ClearChildren();
        }

        void IPhaseListener<GenerateTempArea>.OnPhaseBegin(GenerateTempArea phase)
        {
            Transform runtime = phase.areaData.AreaPrefab.InstantiatePrefab();
            runtime.SetParent(container);

            PriorityTags priority = GameMetricsSettings.Current.AreaPriority;
            GameController.MusicManager.AddMusic(phase.areaData.GlobalSfx, runtime.gameObject, (int)priority + 1, phase.areaData.GlobalSfxVolume);

            if (!runtime.TryGetComponent(out IRuntimeArea runtimeArea))
                Debug.LogError($"[AreaGenerator] Area prefab '{phase.areaData.AreaPrefab.name}' has no RuntimeArea on its root.", runtime);

            phase.SetResult(new TempAreaContext(runtimeArea, runtime.gameObject));
        }

        void IPhaseListener<GenerateTempArea>.OnPhaseEnd(GenerateTempArea phase)
        {
        }
    }
}
