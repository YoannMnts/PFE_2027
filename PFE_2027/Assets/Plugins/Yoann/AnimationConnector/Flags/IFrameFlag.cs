using UnityEngine;

namespace AnimationConnector
{
    public interface IFrameFlag : IConnectorFlag
    {
        int Frame { get; }
        
        TimeWindow IConnectorFlag.Window => new TimeWindow(Frame, Frame);
    }
}