using CustomECS;
using UnityEngine;

namespace PFE.Gameplay.Entities
{
    // Where the body looks, synced by its runtime like PositionComponent
    public struct FacingComponent : IEntityComponent
    {
        public Vector3 Forward { get; private set; }

        public void SetForward(Vector3 forward) => Forward = forward;
    }
}
