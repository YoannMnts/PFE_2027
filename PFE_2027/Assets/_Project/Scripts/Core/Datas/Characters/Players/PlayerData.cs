using Ami.BroAudio;
using PFE.Core.Databases;
using PFE.Core.Fight.BasicAttacks;
using PFE.Core.Fight.Charges;
using PFE.Core.Fight.Dashes;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PFE.Core.Characters.Players
{
    // Stats of a playable character. The game mode gives it to the player when creating it,
    // GameMetricsSettings only references the default one.
    [CreateAssetMenu(menuName = "PFE/Player", fileName = "Player")]
    public class PlayerData : CharacterData
    {
        [field: SerializeField, Min(1f), BoxGroup("Metrics")]
        public float InteractRadius { get; private set; } = 2;
            
        [field: SerializeField, Min(1f), BoxGroup("Metrics")]
        public float FocusRadius { get; private set; } = 10;

        [field: SerializeField, Min(0f), BoxGroup("Metrics")]
        public float FocusAngleWeight { get; private set; } = 0.7f;

        [field: SerializeField, Min(0f), BoxGroup("Metrics")]
        public float FocusDistanceWeight { get; private set; } = 0.3f;

        [field: SerializeField, Range(0f, 1f), BoxGroup("Metrics")]
        public float SwitchFocusThreshold { get; private set; } = 0.7f;

        [field: SerializeField, Range(0f, 1f), BoxGroup("Metrics")]
        public float SwitchFocusReset { get; private set; } = 0.3f;

        [field: SerializeField, BoxGroup("Walk")]
        public SoundID FootstepsSound { get; private set; }
        
        [field: SerializeField, BoxGroup("Attack")]
        public BasicAttackData BasicAttack { get; private set; }

        [field: SerializeField, Min(0f), BoxGroup("Attack")]
        public float AttackInputBuffer { get; private set; } = 0.25f;
        
        [field: SerializeField, BoxGroup("Dash")]
        public ChargeData DefaultDashCharge { get; private set; }

        [field: SerializeField, Range(0, 20), BoxGroup("Dash")]
        public int MaxDashSequency { get; private set; } = 6;
    }
}
