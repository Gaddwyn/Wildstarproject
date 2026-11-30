namespace NexusForever.Game.Abstract.Entity
{
    public interface IHazardManager
    {
        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        void Update(double lastTick);

        /// <summary>
        /// Remove every hazard of the player, and what they did to them.
        /// </summary>
        void Clear();
    }
}
