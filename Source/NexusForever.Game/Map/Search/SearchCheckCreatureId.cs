using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map.Search;

namespace NexusForever.Game.Map.Search
{
    public class SearchCheckCreatureId<T> : ISearchCheck<T> where T : class, IWorldEntity
    {
        private readonly uint creatureId;

        public SearchCheckCreatureId(uint creatureId)
        {
            this.creatureId = creatureId;
        }

        public bool CheckEntity(T entity)
        {
            return entity.CreatureId == creatureId;
        }
    }
}
