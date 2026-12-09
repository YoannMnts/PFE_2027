using System.Threading;
using Helteix.ChanneledProperties;
using Helteix.ChanneledProperties.Priorities;
using Helteix.Tools.Phases;
using PFE.Core.GameControllers;
using UnityEngine;

namespace PFE.Gameplay.BulletTimes
{
    public class BulletTimePhase : PhaseCompletionSource<bool>
    {
        private readonly ChannelKey key = ChannelKey.GetUniqueChannelKey();
        protected override Awaitable Initialize(CancellationToken token)
        {
            GameController.TimeScaleManager.TimeMultiplier.AddPriority(key, PriorityTags.High, GameMetricsSettings.Current.BulletTimeScale);
            return base.Initialize(token);
        }

        protected override Awaitable Dispose(CancellationToken token)
        {
            GameController.TimeScaleManager.TimeMultiplier.RemovePriority(key);
            return base.Dispose(token);
        }
    }
}