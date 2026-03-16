namespace AlphaPTS.Logging
{
    /// <summary>
    /// Log entry severity levels
    /// </summary>
    public enum LogSeverity
    {
        /// <summary>Info level - normal operations</summary>
        Info = 0,

        /// <summary>Warning level - potential issues</summary>
        Warning = 1,

        /// <summary>Error level - errors occurred</summary>
        Error = 2,

        /// <summary>Critical level - system failures</summary>
        Critical = 3
    }
}
