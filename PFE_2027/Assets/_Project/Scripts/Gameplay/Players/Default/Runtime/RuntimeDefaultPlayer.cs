using System;
using AnimationConnector;
using PFE.Core;
using CustomECS;
using Sirenix.OdinInspector;
using TraversalPro;
using UnityEngine;
using UnityEngine.InputSystem;
using PFE.Core.ConnectAnimations;
using PFE.Core.Fight.Dashes;
using PFE.Core.GameControllers;
using PFE.Gameplay.ConnectAnimations;
using PFE.Gameplay.ConnectAnimations.Handlers;
using PFE.Gameplay.BulletTimes;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.Entities;
using PFE.Utilities.Timers;

namespace PFE.Gameplay.Players.Default
{
    public partial class RuntimeDefaultPlayer : RuntimePlayer<DefaultPlayer>
    {
        [SerializeField, BoxGroup("References", true, false, 1f)]
        private Rigidbody rigidBody;

        [SerializeField, BoxGroup("References")] 
        private Transform mesh;
        
        [SerializeField, BoxGroup("References")]
        private PlayerInput playerInput;
        
        [SerializeField, BoxGroup("References")]
        private Animator animator;

        [SerializeField, BoxGroup("References")]
        private CharacterMotor characterMotor;

        [SerializeField, BoxGroup("References")]
        private CharacterRun characterRun;

        // Reference of the stick inputs (yaw only), shared with the CharacterRun.
        // Replaced by the main camera on connection; the prefab's View is only the fallback.
        [SerializeField, BoxGroup("References")]
        private Transform view;
        
        public World World => Address.world;
        
        private CrossRoadGameModeContext gameModeContext;
        private BulletTimePhase bulletTimePhase;
        
        protected override void OnConnected()
        {
            rigidBody.constraints = RigidbodyConstraints.FreezeAll;
            Player.ShowUI.OnValueChanged += SetUIMode;
            
            if (characterMotor != null)
                characterMotor.Moving += OnCharacterMoving;
            else
                Debug.LogError("[RuntimeDefaultPlayer] No CharacterMotor assigned, movement won't be locked during attacks.", this);

            UseMainCameraAsView();

            InitializeAnimation();
            animationEvents.OnFootstepped += OnFootstep;
            
            animationRunner = new AnimationRunner(actionAnimator);

            // What the player's actions do: hits (OnHit picks the reaction of the action), displacements
            if (animationRunner.TryGetHandler(out HitboxHandler hitboxes))
            {
                hitboxes.Setup(hitboxAnchors, this, hitMask);
                hitboxes.OnHit += OnHit;
            }

            if (animationRunner.TryGetHandler(out DisplacementHandler displacements))
                displacements.OnStarted += BeginDisplacement;
            
            InitializeFacing();
            
            
            dashCooldown = new Timer(Player.Data.DefaultDashCharge.Cooldown, Time.deltaTime);
            dashCooldown.OnFinish += OnCooldownFinished;
            currentCharge = Player.Data.MaxDashSequency;
        }

        protected override void OnDisconnected()
        {
            Player.ShowUI.OnValueChanged -= SetUIMode;
            
            if (characterMotor != null)
                characterMotor.Moving -= OnCharacterMoving;
            
            animationEvents.OnFootstepped -= OnFootstep;
            dashCooldown.OnFinish -= OnCooldownFinished;

            DisposeFacing();
        }

        protected override void OnBound(CrossRoadGameModeContext context)
        {
            base.OnBound(context);
            if(Address.TryGetComponentRef<HealthComponent>(out var healthComponentRef))
                healthComponentRef.GetValue().SetCurrent(Player.CurrentHealth);
        }

        protected override void OnUnbound()
        {
            base.OnUnbound();
            if(Address.TryGetComponent<HealthComponent>(out var healthComponent))
                Player.SetHealth(healthComponent.Current);
        }

        private void LateUpdate()
        {
            // The puppet follows the body: position and facing read by the systems (focus, leash, aggro...)
            if (Address.TryGetComponentRef<PositionComponent>(out var positionRef))
                positionRef.GetValue().UpdateCurrentPosition(mesh.position);

            if (Address.TryGetComponentRef<FacingComponent>(out var facingRef))
                facingRef.GetValue().SetForward(mesh.forward);

            UpdateLocomotionAnimation();
            UpdateFocus();

            if (animationRunner == null)
                return;

            animationRunner.LateUpdate();
            TryConsumeAttackRequest();
        }


        private void OnFootstep()
        {
            var footstepsSound = Player.Data.FootstepsSound;
            GameController.SfxManager.PlaySfxOnOwner(footstepsSound, mesh);
        }
        
        
        // Called by the CharacterMotor every FixedUpdate, after CharacterRun wrote the velocity goal
        // and before the motor applies it: every movement constraint goes here.
        private void OnCharacterMoving(ICharacterMotor motor)
        {
            // Read the player's intent before the constraints modify it
            CaptureMoveIntent(motor);
            LockMovementDuringAttack(motor);
            // After the lock: a displacement window (dash, lunge) moves the player even when its input is locked
            ApplyDisplacement(motor);
            ApplyPilgrimLeash(motor);
            
            ComputeTimeScale(motor);
        }

        // Inputs follow the rendered camera (its yaw): turning the camera turns the controls with it,
        // Cinemachine blends included, so the world never has to be rotated
        private void UseMainCameraAsView()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogError("[RuntimeDefaultPlayer] No main camera found, inputs stay relative to the prefab's View.", this);
                return;
            }

            view = mainCamera.transform;
            characterRun.view = view;
        }

        private void LockMovementDuringAttack(ICharacterMotor motor)
        {
            if (animationRunner == null || !animationRunner.TryGetFlag<MovementLock>(out _))
                return;
            
            motor.MoveInput = Vector3.zero;
            motor.LocalVelocityGoal = Vector3.zero;
        }

        private void ComputeTimeScale(ICharacterMotor motor)
        {
            motor.MoveInput *= GameController.TimeScaleManager.TimeMultiplier.Value;
            motor.LocalVelocityGoal *= GameController.TimeScaleManager.TimeMultiplier.Value;
        }

        private void SetUIMode(bool showUI)
        {
            playerInput.SwitchCurrentActionMap(showUI ? "UI" : "Player");
            Cursor.lockState = showUI ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = showUI;
        }
    }
}
