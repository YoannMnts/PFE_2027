using CustomECS;
using UnityEngine;

namespace PFE.Gameplay.Entities
{
    public struct PositionComponent : IEntityComponent
    {
        public Vector3 CurrentPosition { get; private set; }

        public void UpdateCurrentPosition(Vector3 position) => CurrentPosition = position;
    }
}