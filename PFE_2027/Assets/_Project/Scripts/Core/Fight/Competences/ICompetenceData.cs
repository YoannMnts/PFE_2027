using PFE.Core.Scripts.DataMapping.Interfaces;

namespace PFE.Core.Fight.Competences
{
    public interface ICompetenceData : IData
    {
        public string Name { get; }
        public string Description { get; }
        
        public bool IsDiscovered { get; }
    }
}