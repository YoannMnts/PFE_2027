using AnimationConnector;
using CustomECS;
using PFE.Core.ConnectAnimations;
using PFE.Core.Fight.Competences;
using PrimeTween;
using Sirenix.OdinInspector;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.AI;
using PFE.Gameplay.ConnectAnimations;
using PFE.Gameplay.ConnectAnimations.Handlers;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Interactions;
using PFE.Gameplay.Scripts.Components;

namespace PFE.Gameplay.Npcs
{
    [RequireComponent(typeof(BehaviorGraphAgent))]
    public abstract partial class RuntimeNpc : MonoBehaviour, IRuntimeNpc, IRuntimeCharacterEntity, IInteractable
    {
        protected const string BEHAVIOR_SELF_NPC = "SelfNpc";
        protected const string BEHAVIOR_TARGET_POSITION = "TargetPosition";
        protected const string BEHAVIOR_ATTACK_DATA = "AttackData";
        
        [field : SerializeField, BoxGroup("References")]
        public NavMeshAgent NavMeshAgent { get; private set; }
        
        [field : SerializeField, BoxGroup("References")]
        public Transform Mesh { get; private set; }
        
        [SerializeField, BoxGroup("Attacks")]
        private HitboxAnchors hitboxAnchors;
        
        [SerializeField, BoxGroup("Attacks")]
        private LayerMask hitMask;
        
        [field: SerializeField] 
        public Transform DebugFocusModeUI { get; private set; }
        
        public virtual AnimationRunner AnimationRunner { get; protected set;}
        
        public void SetFocusTarget(bool active) => DebugFocusModeUI.gameObject.SetActive(active);

        public virtual EntityAddress Address { get; protected set; }
        public virtual CharacterManager CharacterManager { get; protected set; }
        public void SetActive()
        {
            if(gameObject.activeSelf)
                return;
            
            gameObject.SetActive(true);
        }

        public virtual void Bind(CrossRoadGameModeContext context, EntityAddress address)
        {
            Unbind();
            
            Address = address;
            CharacterManager = context.CharacterManager;
            
            if(!Address.TryGetComponent<NpcTagComponent>(out var npcTagComponent))
                return;
            
            if(Address.TryGetComponentRef<FocusableTagComponent>(out var focusableTagRef))
                focusableTagRef.GetValue().SetFocusAction(SetFocusTarget);
            
            if(Address.TryGetComponentRef<CapacityContainerComponent>(out var capacityOwnerRef))
                capacityOwnerRef.GetValue().SetCapacityAction(LaunchCapacity);
            
            if(Address.TryGetComponentRef<InteractableTagComponent>(out var interactableTagRef))
                interactableTagRef.GetValue().SetInteraction(LaunchInteract);
            
            if(Address.TryGetComponentRef<HealthComponent>(out var healthComponentRef))
                healthComponentRef.GetValue().SetDeathAction(Death);

            NavMeshAgent.speed = npcTagComponent.npcData.Speed;
            
            behaviorGraphAgent.SetVariableValue(BEHAVIOR_SELF_NPC, this);
            behaviorGraphAgent.SetVariableValue(BEHAVIOR_ATTACK_DATA, npcTagComponent.npcData.AttackData);
            
            AnimationRunner = new AnimationRunner(ActionAnimator);

            // Its actions hit through its hitboxes: every hit goes to OnAttackHit
            if (AnimationRunner.TryGetHandler(out HitboxHandler hitboxes))
            {
                hitboxes.Setup(hitboxAnchors, this, hitMask);
                hitboxes.OnHit += OnAttackHit;
            }
        }
        
        public virtual void Unbind()
        {
            Address = EntityAddress.None;
        }


        protected BehaviorGraphAgent behaviorGraphAgent;
        
        protected virtual void Awake()
        {
            behaviorGraphAgent = GetComponent<BehaviorGraphAgent>();
            InitializeAnimation();
            
            if (NavMeshAgent != null)
                NavMeshAgent.updateRotation = Mesh == null;
            
            DebugFocusModeUI?.gameObject.SetActive(false);
        }
        
        protected virtual void OnEnable()
        {
        }

        protected virtual void OnDisable()
        {
        }
        
        protected virtual void Update()
        {
            LockMovementDuringAttack();
            FaceMovement();
            UpdateAnimator();
        }
        
        protected virtual void LateUpdate()
        {
            // First: the position synced to the ECS includes this frame's slide
            ApplyKnockbackDisplacement();

            if (Address.TryGetComponentRef<PositionComponent>(out var componentRef))
                componentRef.GetValue().UpdateCurrentPosition(transform.position);
            
            if(Address.TryGetComponent<AIMovementComponent>(out var aiMovementComponent))
                behaviorGraphAgent.SetVariableValue(BEHAVIOR_TARGET_POSITION, aiMovementComponent.TargetPosition);

            AnimationRunner?.LateUpdate();
        }
        
        // The body leaves with its area: its entity leaves the World with it, so no ghost stays in the queries
        // (an old Fe-Ynn would otherwise get the leash of the next protection). Unity destroys at the end of the
        // frame, outside the ECS tick: no query is running here
        protected virtual void OnDestroy()
        {
            if (Address.IsValid && Address.world.IsAlive(Address.entity))
                Address.world.DestroyEntity(Address.entity);

            Unbind();
        }
        
        public virtual void MoveTo(Vector3 destination)
        {
            if (IsKnockedBack)
                return;

            if (NavMesh.SamplePosition(destination, out var hit, 2f, NavMesh.AllAreas))
            {
                NavMeshAgent.SetDestination(hit.position);
            }
        }
        
        private void OnAttackHit(in HitboxHit hit)
        {
            if (hit.target is not RuntimeNpc npc || WasPushedBy(npc))
                return;

            KnockbackRequest request = PushBackExtension.FromHit(transform.position, hit, HitFallbackDirection, StrengthScale, ChainForMyHits());
            npc.PushBackWithDamage(hit.hitbox.Damage, request);
        }
        
        //c'est le INVOKE qui le lance (dans CCC)
        protected virtual void LaunchCapacity(CompetenceData data)
        {
            AnimationRunner.Play(data);
            Debug.Log("Launching capacity");
        }
        
        
        private void LockMovementDuringAttack()
        {
            if (NavMeshAgent == null || !NavMeshAgent.isOnNavMesh)
                return;

            bool isLocked = 
                !IsKnockedBack 
                && AnimationRunner != null 
                && AnimationRunner.TryGetFlag<MovementLock>(out _);
            
            NavMeshAgent.isStopped = isLocked;

            if (isLocked)
                NavMeshAgent.velocity = Vector3.zero;
        }
        
        protected virtual void OnModifyHealth()
        {
            Tween.PunchScale(transform, Vector3.one * .2f, .3f);
        }

        public virtual void TakeDamage(EntityAddress source, int amount)
        {
            if (PlayerAllyComponent.AreAllies(source, Address))
                return;

            if(!Address.TryGetComponentRef<HealthComponent>(out var healthComponentRef))
                return;
            
            ref var healthComponent = ref healthComponentRef.GetValue();
            healthComponent.AddOrRemove(amount);
            
            OnModifyHealth();
        }

        protected virtual void Death()
        {
            Destroy(gameObject);
        }

        public abstract void LaunchInteract();

    }
}
