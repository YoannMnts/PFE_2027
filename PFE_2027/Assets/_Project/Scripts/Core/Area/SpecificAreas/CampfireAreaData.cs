using Sirenix.OdinInspector;
using UnityEngine;

namespace PFE.Core.Area
{
    [CreateAssetMenu(menuName = "PFE/Areas/Campfire", fileName = "Campfire")]
    public class CampfireAreaData : AreaData
    {
        [field: SerializeField, BoxGroup("References", true, false, 2f)]
        public DialogueAreaData DialogueAreaData { get; private set; }
    }
}