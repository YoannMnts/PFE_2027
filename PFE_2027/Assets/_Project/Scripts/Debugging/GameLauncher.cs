using System.Threading;
using Eflatun.SceneReference;
using Helteix.Tools.Phases;
using PFE.Core;
using PFE.Core.Scripts.DataMapping;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.SceneManagement;
using PFE.Core.Area;
using PFE.Core.GameControllers;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.Areas;

namespace PFE.Debugging
{
    public class GameLauncher : MonoBehaviour
    {
        private class DebugGameMode : CrossRoadGameMode
        {
            private AreaData currentAreaData;
            
            private int startLaunchIndex = int.MaxValue;

            public DebugGameMode(AreaData currentAreaData) : base(SceneReference.FromScenePath(SceneManager.GetActiveScene().path), currentAreaData)
            {
                this.currentAreaData = currentAreaData;
            }
            
            protected override async Awaitable<bool> Execute(CancellationToken token)
            {
                var context = new CrossRoadGameModeContext(this);
                await GameController.GameSceneController.HideLoadingScreen();
    
                for (var i = 0; i < GameMetricsSettings.Current.AreaDatas.Length; i++)
                { 
                    AreaData areaData = GameMetricsSettings.Current.AreaDatas[i];
                    
                    if (areaData == currentAreaData)
                    {
                        startLaunchIndex = i;
                    }

                    if (i >= startLaunchIndex)
                    {
                        currentAreaData = areaData;
                        
                        if (currentAreaData.TryGet(out IAreaContainer container))
                        {
                            await container.LaunchPhase(currentAreaData, context);
                        }
                    }
                }
                
                if (startLaunchIndex == int.MaxValue && currentAreaData.TryGet(out IAreaContainer areaContainer))
                    await areaContainer.LaunchPhase(currentAreaData, context);
                

                return true;
            }
        }
        
        //-----------------------------------------------------------
        
        [SerializeField, BoxGroup("Parameters")]
        private bool launchOnStart = true;
        
        [field : SerializeField, BoxGroup("Area")]
        private AreaData currentArea;
        
        private void Start()
        {
            if(launchOnStart)
                LaunchDebugGameMode();
        }

        private void LaunchDebugGameMode()
        {
            var gameModeController = GameController.GameModeController;
            if (gameModeController.Current != null) 
                return;
            
            DebugGameMode gameMode = new DebugGameMode(currentArea);
            
            gameModeController.StartGameMode(gameMode);
            gameMode.RunAndForget();
        }
    }
}