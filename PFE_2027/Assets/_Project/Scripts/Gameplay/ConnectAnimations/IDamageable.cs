using CustomECS;

namespace PFE.Gameplay.ConnectAnimations
{
    public interface IDamageable
    {
        void TakeDamage(EntityAddress source ,int amount);
    }
}