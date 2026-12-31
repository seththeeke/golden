namespace Golden.Core.Services
{
    /// <summary>Which file of a save slot an operation targets.</summary>
    public enum SaveFileKind
    {
        /// <summary>The main file, <c>&lt;slot&gt;.json</c>.</summary>
        MAIN,

        /// <summary>The backup, the main file a write replaced.</summary>
        BACKUP,
    }
}
