using System.Collections.Generic;
using System.Threading;
using Helteix.ChanneledProperties;
using Helteix.Tools.Phases;
using PFE.Core.ECS;
using PFE.Gameplay.Areas;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Players;
using PFE.Gameplay.Scripts.Components;
using UnityEngine;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Battles
{
    public class ProtectPilgrimPhase : PhaseCompletionSource<bool>
    {
        private readonly CrossRoadGameModeContext gameModeContext;
        private readonly IRuntimeArea currentArea;
        public IEnumerable<IPlayer> Players => gameModeContext.gameMode.Players;
        private ChannelKey interactStateKey;

        public ProtectPilgrimPhase(CrossRoadGameModeContext context, IRuntimeArea currentArea)
        {
            this.gameModeContext = context;
            this.currentArea = currentArea;
        }

        protected override Awaitable Initialize(CancellationToken token)
        {
            var world = gameModeContext.gameMode.World;
            
            // The path only exists once the area is generated
            var feYnnQuery = EntityQuery.Base.WithAll<FeYnnTagComponent>().WithAll<FollowSplineComponent>();
            foreach (var feYnn in world.Query(feYnnQuery))
            {
                // Value change through the ref: allowed during a query
                if (feYnn.TryGetComponentRef<FollowSplineComponent>(out var followSpline))
                    followSpline.GetValue().SetPath(currentArea.Path);
            }
            
            return base.Initialize(token);
        }
    }
}