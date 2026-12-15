using CustomECS;



namespace PFE.Gameplay.Entities
{
    public struct PlayerAllyComponent : IEntityComponent
    {
        public readonly bool isPlayerAlly;
        public PlayerAllyComponent(bool isPlayerAlly)
        {
            this.isPlayerAlly = isPlayerAlly;
        }

        // Same side as 'other': no damage between them
        public bool IsAllyOf(in PlayerAllyComponent other) => isPlayerAlly == other.isPlayerAlly;

        // Same check from two addresses. A side that can't be read counts as an enemy: the hit goes through
        public static bool AreAllies(in EntityAddress a, in EntityAddress b)
            => a.TryGetComponent<PlayerAllyComponent>(out var sideA)
               && b.TryGetComponent<PlayerAllyComponent>(out var sideB)
               && sideA.IsAllyOf(sideB);
    }
}