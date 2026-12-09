using Helteix.Tools.Phases;
using PFE.Core.Area;
using PFE.Core.GameControllers;
using PFE.Gameplay.Areas;
using UnityEngine;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Generations
{
    public struct TempAreaContext
    {
        public readonly IRuntimeArea runtimeArea;
        private readonly GameObject instance;

        public TempAreaContext(IRuntimeArea runtimeArea, GameObject instance)
        {
            this.runtimeArea = runtimeArea;
            this.instance = instance;
        }

        // Destroys only this area and stops only its music: the area below (campfire) takes its music back.
        // Safe to call twice: Unity's null check covers an instance already destroyed.
        public void Release()
        {
            if (instance == null)
                return;

            GameController.MusicManager.RemoveMusic(instance);
            Object.Destroy(instance);
        }
    }
    public class GenerateTempArea : PhaseCompletionSource<TempAreaContext>
    {
        public readonly IAreaData areaData;

        public GenerateTempArea(IAreaData areaData)
        {
            this.areaData = areaData;
        }
    }
}