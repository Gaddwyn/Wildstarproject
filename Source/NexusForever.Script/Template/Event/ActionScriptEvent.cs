namespace NexusForever.Script.Template.Event
{
    public class ActionScriptEvent : IActionScriptEvent
    {
        private Action action;

        public void Initialise(Action action)
        {
            this.action = action;
        }

        public void Invoke()
        {
            action.Invoke();
        }
    }
}
