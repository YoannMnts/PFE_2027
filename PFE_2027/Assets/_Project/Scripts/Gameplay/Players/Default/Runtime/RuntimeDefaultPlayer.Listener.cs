using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Dialogues;
using PFE.Gameplay.CrossRoadGameModes.Phases.Battles;
using PFE.Gameplay.CrossRoadGameModes.Phases.Generations;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Inventories;

namespace PFE.Gameplay.Players.Default
{
    public partial class RuntimeDefaultPlayer : 
        IPhaseListener<BattlePhase>, 
        IPhaseListener<GenerateCharacterPhase>
    {
        private void OnEnable()
        {
            this.Register<BattlePhase>();
            this.Register<GenerateCharacterPhase>();
        }

        private void OnDisable()
        {
            this.Unregister<BattlePhase>();
            this.Unregister<GenerateCharacterPhase>();
        }

        void IPhaseListener<BattlePhase>.OnPhaseBegin(BattlePhase phase)
        {
            rigidBody.constraints = RigidbodyConstraints.FreezeAll;
        }

        void IPhaseListener<BattlePhase>.OnPhaseEnd(BattlePhase phase)
        {
        }

        void IPhaseListener<GenerateCharacterPhase>.OnPhaseBegin(GenerateCharacterPhase phase)
        {
            var playerSpawn = phase.currentRuntimeArea.SpawnPosition;
            
            rigidBody.position = playerSpawn == null ? Vector3.zero : playerSpawn.position;
            rigidBody.constraints = RigidbodyConstraints.FreezeRotation;
            
            phase.gameModeContext.CharacterManager.Bind(Player.Puppet, this);
        }

        void IPhaseListener<GenerateCharacterPhase>.OnPhaseEnd(GenerateCharacterPhase phase)
        {
        }
    }
}