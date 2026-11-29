using PFE.Core.Audio;
using UnityEngine;
using PFE.Core.Databases;
using PFE.Core.GameModes;
using PFE.Core.GameSettings;

namespace PFE.Core
{
    public static class GameController
    {
        public static GameSceneController GameSceneController { get; private set; }
        public static GameModeController GameModeController { get; private set; }
        public static GameDatabase GameDatabase { get; private set; }
        public static MusicManager  MusicManager { get; private set; }
        public static SFXManager  SfxManager { get; private set; }


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            GameSceneController = new GameSceneController();
            GameModeController = new GameModeController();
            GameDatabase = new GameDatabase();
            MusicManager = new MusicManager();
            SfxManager = new SFXManager();

            
            GameDatabase.Load();
        }
    }
}