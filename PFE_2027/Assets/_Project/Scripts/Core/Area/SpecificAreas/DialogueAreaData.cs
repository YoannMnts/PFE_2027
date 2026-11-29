
using Sirenix.OdinInspector;
using UnityEngine;
using PFE.Core.Dialogues;

namespace PFE.Core.Area
{
    [CreateAssetMenu(menuName = "PFE/Areas/Dialogue", fileName = "Dialogue")]
    public class DialogueAreaData : AreaData
    {
        [field: SerializeField, BoxGroup("Base")]
        public TalkData TalkData { get; private set; }
    }
}