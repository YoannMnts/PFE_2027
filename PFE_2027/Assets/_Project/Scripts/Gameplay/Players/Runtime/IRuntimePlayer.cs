namespace PFE.Gameplay.Players
{
    public interface IRuntimePlayer<out T>
    {
        public T Player { get; }
    }
}