using NexusForever.WorldServer.Command.Context;

namespace NexusForever.WorldServer.Command.Convert
{
    [Convert(typeof(float))]
    public class FloatParameterConverter : IParameterConvert
    {
        public object Convert(ICommandContext context, ParameterQueue queue)
        {
            // the decimal separator is a point whatever the culture of the server (a comma is taken too: a French keyboard types it)
            return float.Parse(queue.Dequeue().Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
