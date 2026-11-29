
using PFE.Core.Scripts.DataMapping.Attributes;
using PFE.Core.Scripts.DataMapping.Interfaces;
using UnityEngine;
using PFE.Core.Area;
using PFE.Gameplay.CrossRoadGameModes;

namespace PFE.Gameplay.Areas
{
    [GenerateContainer]
    public interface IArea<in TData> : IBehaviour<TData> where TData : IAreaData
    {
        [AddToContainer]
        Awaitable LaunchPhase(TData data, CrossRoadGameModeContext context);
    }
}