using System.Collections.Generic;
using System.Threading;
using CustomECS;
using Eflatun.SceneReference;
using UnityEngine;
using UnityEngine.Pool;
using PFE.Core;
using PFE.Core.Area;
using PFE.Core.GameControllers;
using PFE.Core.GameModes;
using PFE.Gameplay.Npcs;
using PFE.Gameplay.Players;
using PFE.Gameplay.Players.Default;
using SystemRunner = CustomECS.SystemRunner;

namespace PFE.Gameplay.CrossRoadGameModes
{
    public class CrossRoadGameMode :  GameMode<bool>
    {
        public IEnumerable<IPlayer> Players => players.Values;
        public int PlayerCount => players.Count;
        
        public World World { get; private set; }
        public SystemRunner SystemRunner { get; private set; }
        public NpcManager NpcManager { get; private set; }
        
        private SceneReference sceneToLoad;
        private AreaData currentAreaData;
        private int startLaunchIndex = int.MaxValue;
        private Dictionary<int, IPlayer> players;
        
        
        public CrossRoadGameMode(SceneReference sceneToLoad, AreaData currentAreaData)
        {
            this.sceneToLoad = sceneToLoad;
            this.currentAreaData = currentAreaData;
        }
        
        protected override async Awaitable Initialize(CancellationToken token)
        {
            if (sceneToLoad is null)
            {
                sceneToLoad = GameSceneSettings.Current.Game;
            }
            await GameController.GameSceneController.LoadSceneWithLoadingScreen(sceneToLoad);

            World = new World(64);
            SystemRunner = new SystemRunner(World);
            
            players = DictionaryPool<int, IPlayer>.Get();
            players.Add(0, new DefaultPlayer(GameMetricsSettings.Current.PlayerData));
            
            NpcManager = new NpcManager(new CrossRoadGameModeContext(this));
        }

        protected override async Awaitable<bool> Execute(CancellationToken token)
        {
            /*
            CrossRoadGameModeContext context = new CrossRoadGameModeContext(this);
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
            //TODO fin du jeu => renvoie écran de fin => renvoie écran de start
            */
            return true;
        }

        protected override Awaitable Dispose(CancellationToken token)
        {
            SystemRunner.Dispose();
            DictionaryPool<int, IPlayer>.Release(players);

            return base.Dispose(token);
        }
    }
}