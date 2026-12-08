using Helteix.Tools.Phases;
using PFE.Core.Area;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Dialogues;
using UnityEngine;

namespace PFE.Gameplay.Areas
{
    public partial class DialogueArea : IArea<DialogueAreaData>
    {
        public async Awaitable LaunchPhase(DialogueAreaData data, CrossRoadGameModeContext context)
        {
            var dialoguePhase = new DialoguePhase(context, data);
            await dialoguePhase.Run();
        }
    }
}