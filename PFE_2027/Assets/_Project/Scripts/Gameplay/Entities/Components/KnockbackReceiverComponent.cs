using Helteix.ChanneledProperties.Formulas;
using PFE.Core.ECS;
using PFE.Core.Fight;

namespace PFE.Gameplay.Entities
{
    // How this entity reacts to hits (permanent, built from its PushbackData at setup)
    public readonly struct KnockbackReceiverComponent : IEntityComponent
    {
        public readonly PushbackData data;

        // Meters travelled for a strength of 1; armor, stun, buffs... are channels on it
        public readonly Formula<float> distancePerStrength;

        public KnockbackReceiverComponent(PushbackData data)
        {
            this.data = data;
            distancePerStrength = new Formula<float>(data.DistancePerStrength);
        }
    }
}
