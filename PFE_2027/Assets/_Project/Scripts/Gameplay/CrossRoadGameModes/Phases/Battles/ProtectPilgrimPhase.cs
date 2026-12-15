using System.Collections.Generic;
using System.Threading;
using CustomECS;
using Helteix.ChanneledProperties;
using Helteix.Tools.Phases;
using PFE.Gameplay.Areas;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Players;
using PFE.Gameplay.Scripts.Components;
using UnityEngine;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Battles
{
    public class ProtectPilgrimPhase : PhaseCompletionSource<bool>
    {
        public readonly CrossRoadGameModeContext gameModeContext;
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
            
            var feYnnQuery = EntityQuery.Base.WithAll<FeYnnTagComponent>().WithAll<FollowSplineComponent>();
            foreach (var feYnn in world.Query(feYnnQuery))
            {
                if (feYnn.TryGetComponentRef<FollowSplineComponent>(out var followSpline))
                    followSpline.GetValue().SetPath(currentArea.Path);

                // The leash only exists while the pilgrim is being protected
                feYnn.AddComponent(new LeashCenterTag());
            }
            
            return base.Initialize(token);
        }

        protected override Awaitable Dispose(CancellationToken token)
        {
            var world = gameModeContext.gameMode.World;

            // The protection is over: no more leash. Removing during a query goes through the CommandBuffer
            var centerQuery = EntityQuery.Base.WithAll<LeashCenterTag>();
            foreach (var center in world.Query(centerQuery))
                center.ScheduleRemoveComponent<LeashCenterTag>();

            return base.Dispose(token);
        }
    }
}