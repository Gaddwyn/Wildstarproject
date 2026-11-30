using NexusForever.Game.Abstract.Entity;

namespace NexusForever.Script.Template.Event
{
    public interface IEntityWanderEvent : IScriptEvent
    {
        void Initialise(ICreatureEntity owner, float range, float speed);
    }
}
