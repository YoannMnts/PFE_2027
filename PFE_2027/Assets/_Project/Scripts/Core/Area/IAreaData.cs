using System.Collections.Generic;
using PFE.Core.Scripts.DataMapping.Interfaces;
using UnityEngine;
using Transform = UnityEngine.Transform;

namespace PFE.Core.Area
{
    public interface IAreaData : IData
    {
        public Transform AreaPrefab { get;  }
        public List<SpawnPoint> SpawnPoints { get;  }
        public AudioClip GlobalSfx { get;  }
        public float GlobalSfxVolume { get;  }
    }
}