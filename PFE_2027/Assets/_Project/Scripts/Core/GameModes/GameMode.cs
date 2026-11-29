using Helteix.Tools.Phases;
using PFE.Core.Area;


namespace PFE.Core.GameModes
{
    public interface IGameMode : IPhase
    {
        
    }
    
    public abstract class GameMode<T> : Phase<T>, IGameMode
    {
        public CampfireAreaData CampfireAreaData { get; private set; }
    }
}