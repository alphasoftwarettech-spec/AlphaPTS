using System;

namespace AlphaPTS.Core.Interfaces
{
    /// <summary>
    /// Logging abstraction interface
    /// Allows easy switching between different logging implementations
    /// </summary>
    public interface ILogger
    {
        void Debug(string message);
        void Debug(string message, params object[] args);
        
        void Info(string message);
        void Info(string message, params object[] args);
        
        void Warning(string message);
        void Warning(string message, params object[] args);
        
        void Error(string message);
        void Error(string message, Exception ex);
        void Error(string message, params object[] args);
        
        void Fatal(string message);
        void Fatal(string message, Exception ex);
    }
    
    /// <summary>
    /// Log levels for filtering
    /// </summary>
    public enum LogLevel
    {
        Debug = 0,
        Info = 1,
        Warning = 2,
        Error = 3,
        Fatal = 4
    }
}
