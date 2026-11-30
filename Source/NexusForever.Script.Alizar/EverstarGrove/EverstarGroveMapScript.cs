using System.Numerics;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Trigger;
using NexusForever.Game.Abstract.Map;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    [ScriptFilterOwnerId(990)]
    public class EverstarGroveMapScript : IMapScript, IOwnedScript<IBaseMap>
    {
        public enum Quest : ushort
        {
            NaturesUprising = 6296
        }

        #region Dependency Injection

        private readonly ICinematicFactory cinematicFactory;
        private readonly IEntityFactory entityFactory;

        public EverstarGroveMapScript(
            ICinematicFactory cinematicFactory,
            IEntityFactory entityFactory)
        {
            this.cinematicFactory = cinematicFactory;
            this.entityFactory    = entityFactory;
        }

        #endregion

        public void OnLoad(IBaseMap owner)
        {
            IGridTriggerEntity entranceTrigger = entityFactory.CreateEntity<IGridTriggerEntity>();
            entranceTrigger.Initialise(990001, 2f);
            entranceTrigger.AddToMap(owner, new Vector3(-210.72809f, -937.5913f, -3012.7011f));

            IGridTriggerEntity exitTrigger = entityFactory.CreateEntity<IGridTriggerEntity>();
            exitTrigger.Initialise(990002, 2f);
            exitTrigger.AddToMap(owner, new Vector3(-241.87196f, -1119.0529f, -3012.3289f));
        }

        public void OnAddToMap(IGridEntity entity)
        {
            if (entity is not IPlayer player)
                return;

            if (player.QuestManager.GetQuestState(Quest.NaturesUprising) == null)
                player.CinematicManager.QueueCinematic(cinematicFactory.CreateCinematic<IEverstarGroveOnCreate>());
        }
    }
}
