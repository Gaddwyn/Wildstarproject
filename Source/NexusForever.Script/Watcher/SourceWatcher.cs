using Microsoft.Extensions.Logging;

namespace NexusForever.Script.Watcher
{
    public class SourceWatcher : Watcher, ISourceWatcher
    {
        #region Dependency Injection

        public SourceWatcher(
            ILogger<ISourceWatcher> log)
            : base(log)
        {
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="ISourceWatcher"/> with supplied path.
        /// </summary>
        public override void Initialise(string path)
        {
            var watcher = new FileSystemWatcher
            {
                Path                  = path,
                Filter                = "*.cs",
                IncludeSubdirectories = true,
                // only real modifications: LastAccess/Attributes/Security also fire when a file is merely read, scanned or indexed (editor,
                // antivirus, grep), which triggered pointless script reloads that then failed while the files were in use
                NotifyFilter          = NotifyFilters.CreationTime | NotifyFilters.DirectoryName | NotifyFilters.FileName
                    | NotifyFilters.LastWrite | NotifyFilters.Size,
            };

            watcher.Changed += RaiseEvent;
            watcher.Created += RaiseEvent;
            watcher.Deleted += RaiseEvent;
            watcher.Renamed += RaiseEvent;
            Initialise(watcher);
        }
    }
}
