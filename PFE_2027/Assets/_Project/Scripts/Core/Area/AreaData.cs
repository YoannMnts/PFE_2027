using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using PFE.Core.Databases;
using Transform = UnityEngine.Transform;

namespace PFE.Core.Area
{
    public class AreaData : GameDatabaseObject, IAreaData
    {
        [field: SerializeField, BoxGroup("References", true, false, 1f)]
        public Transform AreaPrefab { get; private set; }

        [field: SerializeField, BoxGroup("Base")]
        public List<SpawnPoint> SpawnPoints { get; private set; }

        [field: SerializeField, BoxGroup("SoundDesign")]
        public AudioClip GlobalSfx { get; private set; }

        [field: SerializeField, BoxGroup("SoundDesign")]
        public float GlobalSfxVolume { get; private set; } = 1f;
    }
}