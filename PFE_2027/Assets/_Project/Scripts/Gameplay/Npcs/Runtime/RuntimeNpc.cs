using Helteix.ChanneledProperties.Formulas;
using PrimeTween;
using Sirenix.OdinInspector;
using Unity.Behavior;
using UnityEngine;
using UnityEngine.AI;
using PFE.Core.ECS;
using PFE.Gameplay.ConnectAnimations;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.Entities;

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
        
        public abstract AnimationRunner AnimationRunner { get; protected set;}
        public abstract EntityAddress Address { get; protected set; }
        public abstract NpcManager NpcManager { get; protected set; }
        public void SetActive()
        {
            if(gameObject.activeSelf)
                return;
            
            gameObject.SetActive(true);
        }

        public abstract void Connect(CrossRoadGameModeContext context, EntityAddress address);
        public abstract void Disconnect();


        // Meters travelled for a knockback of strength 1. Starts at PushbackData.Distance (built in Setup), lasting
        // modifiers (armor, stun, buffs) are channels: Multiply(key, value, orderInGroup: unique >= 1).
        public Formula<float> KnockbackDistance { get; protected set; }

        protected BehaviorGraphAgent behaviorGraphAgent;
        
        protected virtual void Awake()
        {
            behaviorGraphAgent = GetComponent<BehaviorGraphAgent>();
            InitializeAnimation();
            
            if (NavMeshAgent != null)
                NavMeshAgent.updateRotation = Mesh == null;
        }
        
        protected virtual void Update()
        {
            UpdateKnockback();
            FaceMovement();
            UpdateAnimator();
        }
        
        protected virtual void LateUpdate()
        {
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
        
        protected virtual void OnModifyHealth(float currentHealth)
        {
            Tween.PunchScale(transform, Vector3.one * .2f, .3f);
        }
        
        public abstract void ApplyKnockback(in KnockbackRequest request);
        public abstract void TakeDamage(int amount);
    }
}
