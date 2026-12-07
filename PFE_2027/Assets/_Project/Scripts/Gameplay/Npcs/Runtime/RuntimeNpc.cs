using PFE.Core.ConnectAnimations;
using PrimeTween;
using Sirenix.OdinInspector;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.AI;
using PFE.Core.ECS;
using PFE.Gameplay.ConnectAnimations;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.Components;

namespace PFE.Gameplay.Npcs
{
    [RequireComponent(typeof(BehaviorGraphAgent))]
    public abstract partial class RuntimeNpc : MonoBehaviour, IRuntimeNpc, IRuntimeEntity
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
        public virtual NpcManager NpcManager { get; protected set; }
        public void SetActive()
        {
            if(gameObject.activeSelf)
                return;
            
            gameObject.SetActive(true);
        }

        public virtual void Connect(CrossRoadGameModeContext context, EntityAddress address)
        {
            Disconnect();
            
            Address = address;
            NpcManager = context.NpcManager;
            
            if(!Address.TryGetComponent<NpcTagComponent>(out var npcTagComponent))
                return;
            
            if(Address.TryGetComponentRef<FocusableTagComponent>(out var focusableTagRef))
                focusableTagRef.GetValue().SetFocusAction(SetFocusTarget);

            NavMeshAgent.speed = npcTagComponent.npcData.Speed;
            
            behaviorGraphAgent.SetVariableValue(BEHAVIOR_SELF_NPC, this);
            behaviorGraphAgent.SetVariableValue(BEHAVIOR_ATTACK_DATA, npcTagComponent.npcData.AttackData);
            
            var attackContext = new AnimationContext(ActionAnimator, hitboxAnchors, this, hitMask, OnAttackHit);
            AnimationRunner = new AnimationRunner(attackContext);
            
            OnSetup(context);
        }
        
        protected virtual void OnSetup(CrossRoadGameModeContext context) { }

        public virtual void Disconnect()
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

            if (Address.TryGetComponentRef<AIMovementComponent>(out var componentRef))
            {
                ref var component = ref componentRef.GetValue();
                component.UpdateCurrentPosition(transform.position);
                behaviorGraphAgent.SetVariableValue(BEHAVIOR_TARGET_POSITION, component.TargetPosition);
            }

            AnimationRunner?.LateTick();
        }
        
        protected virtual void OnDestroy() => Disconnect();
        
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
            if (hit.target is not IRuntimeNpc npc || WasPushedBy(npc))
                return;

            KnockbackRequest request = PushBackExtension.FromHit(transform.position, hit, HitFallbackDirection, StrengthScale, ChainForMyHits());
            npc.PushBackWithDamage(hit.hitbox.Damage, request);
        }
        
        private void LockMovementDuringAttack()
        {
            if (NavMeshAgent == null || !NavMeshAgent.isOnNavMesh)
                return;

            bool isLocked = 
                !IsKnockedBack 
                && AnimationRunner != null 
                && AnimationRunner.Has<MovementLock>(out _);
            
            NavMeshAgent.isStopped = isLocked;

            if (isLocked)
                NavMeshAgent.velocity = Vector3.zero;
        }
        
        protected virtual void OnModifyHealth(float currentHealth)
        {
            Tween.PunchScale(transform, Vector3.one * .2f, .3f);
        }

        public virtual void TakeDamage(int amount)
        {
            if(!Address.TryGetComponentRef<HealthComponent>(out var healthComponentRef))
                return;
            
            ref var healthComponent = ref healthComponentRef.GetValue();
            healthComponent.AddOrRemove(amount);
        }
    }
}
