using Ami.BroAudio;
using PFE.Core.Databases;
using PFE.Core.Fight.BasicAttacks;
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
        public float FocusRadius { get; private set; } = 10;

        // Focus target choice: cost = angle part * FocusAngleWeight + distance part * FocusDistanceWeight (lowest wins)
        [field: SerializeField, Min(0f), BoxGroup("Metrics")]
        public float FocusAngleWeight { get; private set; } = 0.7f;

        [field: SerializeField, Min(0f), BoxGroup("Metrics")]
        public float FocusDistanceWeight { get; private set; } = 0.3f;

        // Right stick: magnitude needed to switch target, and the one under which the stick counts as released
        // (re-arms the switch). Reset must stay below Threshold
        [field: SerializeField, Range(0f, 1f), BoxGroup("Metrics")]
        public float SwitchFocusThreshold { get; private set; } = 0.7f;

        [field: SerializeField, Range(0f, 1f), BoxGroup("Metrics")]
        public float SwitchFocusReset { get; private set; } = 0.3f;

        [field: SerializeField, BoxGroup("Walk")]
        public SoundID FootstepsSound { get; private set; }
        
        // First attack of the combo chain (the next ones follow AttackData.Next)
        [field: SerializeField, BoxGroup("Attack")]
        public BasicAttackData BasicAttack { get; private set; }

        // How long (in seconds) an attack press stays valid while waiting for the combo window to open
        [field: SerializeField, Min(0f), BoxGroup("Attack")]
        public float AttackInputBuffer { get; private set; } = 0.25f;
        
        // Dash of this character: animation, windows (Displacement for the movement), duration and cooldown.
        // Its ChargeUp flag (if any) gives the charge levels and the dash each of them releases.
        [field: SerializeField, BoxGroup("Dash")]
        public DashData DefaultDash { get; private set; }
        
        [field: SerializeField, BoxGroup("Dash")]
        public int MaxDashSequency { get; private set; }
    }
}
