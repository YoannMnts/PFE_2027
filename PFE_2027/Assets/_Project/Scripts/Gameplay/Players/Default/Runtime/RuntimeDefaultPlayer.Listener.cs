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
        IPhaseListener<GenerateCharacterPhase>,
        IPhaseListener<DialoguePhase>
    {
        // Where the player was before a temporary area moved it: put back when the dialogue ends
        private Vector3? positionBeforeTempArea;

        private void OnEnable()
        {
            this.Register<BattlePhase>();
            this.Register<GenerateCharacterPhase>();
            this.Register<DialoguePhase>();
        }

        private void OnDisable()
        {
            this.Unregister<BattlePhase>();
            this.Unregister<GenerateCharacterPhase>();
            this.Unregister<DialoguePhase>();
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

            if (phase.isTemporary)
            {
                // A temporary area has no puppet of its own: the player keeps the one of the area below,
                // and only moves if the temporary area gives it a place
                if (playerSpawn == null)
                    return;

                positionBeforeTempArea = rigidBody.position;
                rigidBody.position = playerSpawn.position;
                return;
            }

            rigidBody.position = playerSpawn == null ? Vector3.zero : playerSpawn.position;
            rigidBody.constraints = RigidbodyConstraints.FreezeRotation;

            phase.gameModeContext.CharacterManager.Bind(Player.Puppet.entity, this);
        }

        void IPhaseListener<GenerateCharacterPhase>.OnPhaseEnd(GenerateCharacterPhase phase)
        {
        }

        void IPhaseListener<DialoguePhase>.OnPhaseBegin(DialoguePhase phase)
        {
        }

        void IPhaseListener<DialoguePhase>.OnPhaseEnd(DialoguePhase phase)
        {
            if (positionBeforeTempArea is not Vector3 position)
                return;

            rigidBody.position = position;
            positionBeforeTempArea = null;
        }
    }
}