

using UnityEngine;
using UnityEngine.Splines;

namespace PFE.Gameplay.Areas
{
    public interface IRuntimeArea
    {
        Transform SpawnPosition { get; }
        SplineContainer Path { get; }
        
        bool TryGetAnchor(string id, out Transform anchor);
    }
}
