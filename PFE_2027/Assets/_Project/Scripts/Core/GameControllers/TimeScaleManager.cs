using Helteix.ChanneledProperties.Priorities;
using UnityEngine;

namespace PFE.Core.GameControllers
{
    public class TimeScaleManager
    {
        public Priority<float> TimeMultiplier { get ; private set;}

        public TimeScaleManager()
        {
            TimeMultiplier = new Priority<float>(GameMetricsSettings.Current.DefaultTimeScale);
        }
    }
}