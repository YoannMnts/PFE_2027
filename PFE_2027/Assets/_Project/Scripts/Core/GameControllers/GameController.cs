using PFE.Core.Audio;
using PFE.Core.Databases;
using PFE.Core.GameModes;
using UnityEngine;

namespace PFE.Core.GameControllers
{
    public static class GameController
    {
        public static GameSceneController GameSceneController { get; private set; }
        public static GameModeController GameModeController { get; private set; }
        public static GameDatabase GameDatabase { get; private set; }
        public static MusicManager  MusicManager { get; private set; }
        public static SFXManager  SfxManager { get; private set; }
        public static TimeScaleManager TimeScaleManager { get; private set; }
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            GameSceneController = new GameSceneController();
            GameModeController = new GameModeController();
            GameDatabase = new GameDatabase();
            MusicManager = new MusicManager();
            SfxManager = new SFXManager();
            TimeScaleManager = new TimeScaleManager();
            
            GameAudioListener.Instance.Init();
            
            GameDatabase.Load();
        }
    }
}