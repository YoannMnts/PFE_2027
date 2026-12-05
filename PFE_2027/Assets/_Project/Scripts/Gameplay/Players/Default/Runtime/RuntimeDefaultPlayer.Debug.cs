using Sirenix.OdinInspector;

namespace PFE.Gameplay.Players.Default
{
    public partial class RuntimeDefaultPlayer
    {
#if UNITY_EDITOR
        [Button, DisableInEditorMode]
        public void DebugDamage(int damage)
        {
            TakeDamage(damage);
        }
        
        private void OnDrawGizmosSelected()
        {
        }
#endif
    }
}