using Helteix.ChanneledProperties.Formulas;
using Sirenix.OdinInspector;
using UnityEngine;
using PFE.Core.ECS;
using PFE.Core.ConnectAnimations;
using PFE.Core.Fight;
using PFE.Gameplay.ConnectAnimations;
using PFE.Core.NPCs;
using PFE.Gameplay.BulletTimes;
using PFE.Gameplay.Entities;
using PFE.Gameplay.CrossRoadGameModes;

namespace PFE.Gameplay.Npcs
{
    // Base of NPC runtimes: receives its typed instance through Npc<TData, TInstance>.CreateInstance
    public abstract class RuntimeNpc<TData> : RuntimeNpc
        where TData : NpcData 
    {
        [SerializeField, BoxGroup("Attacks")]
        private HitboxAnchors hitboxAnchors;
        
        [SerializeField, BoxGroup("Attacks")]
        private LayerMask hitMask;
        
        public override HitboxRunner HitboxRunner { get; protected set; }
        public override EntityAddress Address { get; protected set; }
        public override NpcManager NpcManager { get; protected set; }

        protected virtual void OnEnable()
        {
        }

        protected virtual void OnDisable()
        {
        }


        public override void Connect(CrossRoadGameModeContext context, EntityAddress address)
        {
            Disconnect();
            
            Address = address;
            NpcManager = context.NpcManager;
            
            if(!Address.TryGetComponent<NpcTagComponent>(out var npcTagComponent))
                return;
            
            behaviorGraphAgent.SetVariableValue(BEHAVIOR_SELF_NPC, this);
            behaviorGraphAgent.SetVariableValue(BEHAVIOR_ATTACK_DATA, npcTagComponent.npcData.AttackData);
            
            NavMeshAgent.speed = instance.data.Speed;
            
            var attackContext = new AnimationContext(ActionAnimator, hitboxAnchors, this, hitMask, OnAttackHit);
            AnimationRunner = new AnimationRunner(attackContext);

            // Base distance from the data; 0 when this NPC can't be pushed (no PushbackData, e.g. the pilgrim)
            PushbackData pushback = npcTagComponent.npcData.PushbackData;
            KnockbackDistance = new Formula<float>(pushback != null ? pushback.Distance : 0f);

            if (address.TryGetComponent<HealthComponent>(out var healthComponent))
                healthComponent.Health.OnValueChanged += OnModifyHealth; 
            
            OnSetup(context);
        }

        public override void Disconnect()
        {
            Address = default;
        }
        
        protected virtual void OnSetup(CrossRoadGameModeContext context) { }

        protected override void Update()
        {
            LockMovementDuringAttack();
            NavMeshAgent.speed = instance.data.Speed.WithTimeScale();
            
            base.Update();
            
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();

            if(Address.TryGetComponent<AIMovementComponent>(out var component))
                behaviorGraphAgent.SetVariableValue(BEHAVIOR_TARGET_POSITION, component.TargetPosition);

            AnimationRunner?.LateTick();
        }

        protected virtual void OnDestroy() => Disconnect();

        [Button, DisableInEditorMode]
        public void DebugDamage(int damage) => TakeDamage(damage);

        public override void TakeDamage(int amount)
        {
            if(!Address.TryGetComponentRef<HealthComponent>(out var healthComponentRef))
                return;
            
            ref var healthComponent = ref healthComponentRef.GetValue();
            healthComponent.AddOrRemove(amount);
        }

        private void OnAttackHit(in HitboxHit hit)
        {
            if (hit.target is not IRuntimeNpc npc || IsKnockbackSource(npc))
                return;

            KnockbackRequest request = PushBackExtension.FromHit(transform.position, hit, HitFallbackDirection, StrengthScale, this);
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
        
        public override void ApplyKnockback(in KnockbackRequest request)
        {
            if (NavMeshAgent == null || !NavMeshAgent.isOnNavMesh)
                return;

            if(!Address.TryGetComponent<NpcTagComponent>(out var component))
                return;
            
            if(component.npcData.PushbackData == null)
                return;

            var pushback = component.npcData.PushbackData;
            KnockbackRequest final = pushback.Redirect != null
                ? request.WithDirection(RedirectKnockback(request.direction, pushback.Redirect, hitMask))
                : request;

            // The whole computation: what the hitter sends * how far this NPC goes for a strength of 1
            float distance = final.strength * KnockbackDistance.Value;
            float duration = StartKnockback(final, distance, pushback.ProgressOverTime);
            if (duration <= 0f)
                return;

            // Replaces the current attack; its animation lasts as long as the curve (PlayDuration),
            // a new hit restarts both
            AnimationRunner?.Begin(pushback);

            NavMeshAgent.ResetPath();
            NavMeshAgent.velocity = Vector3.zero;
        }
    }
}