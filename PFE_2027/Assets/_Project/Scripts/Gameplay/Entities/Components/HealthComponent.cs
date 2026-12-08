using CustomECS;
using Helteix.ChanneledProperties;
using Helteix.ChanneledProperties.Formulas;


namespace PFE.Gameplay.Entities
{
    public struct HealthComponent : IEntityComponent
    {
        public Formula<float> Health { get; private set; }
        
        private readonly ChannelKey key;

        public HealthComponent(float maxHealth)
        {
            Health = new Formula<float>(maxHealth);
            key = ChannelKey.GetUniqueChannelKey();
        }

        public void AddOrRemove(int amount)
        {
            Health.Subtract(key, amount);
        }
    }
}