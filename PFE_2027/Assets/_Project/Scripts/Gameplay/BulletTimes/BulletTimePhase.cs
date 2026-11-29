using System.Threading;
using Helteix.Tools.Phases;
using UnityEngine;
using PFE.Core.GameSettings;

namespace PFE.Gameplay.BulletTimes
{
    public class BulletTimePhase : PhaseCompletionSource<bool>
    {
        protected override Awaitable Initialize(CancellationToken token)
        {
            TimeScaleManager.SetTimeScale(GameMetricsSettings.Current.BulletTimeScale);
            return base.Initialize(token);
        }

        protected override Awaitable Dispose(CancellationToken token)
        {
            TimeScaleManager.SetTimeScale(GameMetricsSettings.Current.DefaultTimeScale);
            return base.Dispose(token);
        }
    }
}