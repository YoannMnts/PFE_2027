using System;
using Helteix.Tools.Settings;
using UnityEngine;

namespace PFE.Core.GameControllers
{
    [Serializable, AutoGenerateGameSettings, GameSettingsTitle("Game Assets"), GameSettingsPath("PFE/Game Assets")]
    public class GameAssets : GameSettings<GameAssets>
    {
        [field: SerializeField]
        public AudioSource BGMAudioSource { get; private set; }

    }
}
