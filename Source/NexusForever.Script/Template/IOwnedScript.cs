namespace NexusForever.Script.Template
{
    /// <summary>
    /// <typeparamref name="T"/> is contravariant so a script written against a base owner type (e.g. <c>IOwnedScript&lt;IWorldEntity&gt;</c>)
    /// is still found by <see cref="Filter.ScriptFilterSearch.FilterByScriptType{T}"/> when searching for a more derived owner
    /// (e.g. <c>IOwnedScript&lt;ICreatureEntity&gt;</c>). Without this, the search's <c>IsAssignableFrom</c> check would reject the
    /// script entirely - no error, it just silently never gets invoked - whenever a subtype's Initialise() re-scopes the search
    /// to a more specific owner interface than the one the script declared.
    /// </summary>
    public interface IOwnedScript<in T> : IScript
    {
        /// <summary>
        /// Invoked when <see cref="IOwnedScript{T}"/> is loaded with <typeparamref name="T"/> owner.
        /// </summary>
        /// <remarks>
        /// This will be invoked after <see cref="IScript.OnLoad"/>.
        /// </remarks>
        void OnLoad(T owner)
        {
        }
    }
}
