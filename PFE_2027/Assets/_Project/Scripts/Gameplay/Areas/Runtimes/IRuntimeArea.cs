

using UnityEngine;
using UnityEngine.Splines;

namespace PFE.Gameplay.Areas
{
    public interface IRuntimeArea
    {
        Transform SpawnPosition { get; }

        // Root of the area instance: what is parented here is destroyed with the area
        Transform Root { get; }
        SplineContainer Path { get; }
        
        bool TryGetAnchor(string id, out Transform anchor);
    }
}
