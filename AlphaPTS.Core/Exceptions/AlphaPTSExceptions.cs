using System;

namespace AlphaPTS.Core.Exceptions
{
    /// <summary>
    /// Base exception for AlphaPTS application
    /// </summary>
    public class AlphaPTSException : Exception
    {
        public string ErrorCode { get; }
        
        public AlphaPTSException(string message) : base(message) { }
        public AlphaPTSException(string message, string errorCode) : base(message) { ErrorCode = errorCode; }
        public AlphaPTSException(string message, Exception innerException) : base(message, innerException) { }
    }
    
    /// <summary>
    /// Camera-related exceptions
    /// </summary>
    public class CameraException : AlphaPTSException
    {
        public int? CameraId { get; }
        
        public CameraException(string message) : base(message, "CAM001") { }
        public CameraException(string message, int cameraId) : base(message, "CAM001") { CameraId = cameraId; }
        public CameraException(string message, Exception innerException) : base(message, innerException) { }
    }
    
    /// <summary>
    /// Stream-related exceptions
    /// </summary>
    public class StreamingException : AlphaPTSException
    {
        public string StreamUrl { get; }
        
        public StreamingException(string message) : base(message, "STR001") { }
        public StreamingException(string message, string streamUrl) : base(message, "STR001") { StreamUrl = streamUrl; }
        public StreamingException(string message, Exception innerException) : base(message, innerException) { }
    }
    
    /// <summary>
    /// Database-related exceptions
    /// </summary>
    public class DatabaseException : AlphaPTSException
    {
        public string Query { get; }
        
        public DatabaseException(string message) : base(message, "DB001") { }
        public DatabaseException(string message, string query) : base(message, "DB001") { Query = query; }
        public DatabaseException(string message, Exception innerException) : base(message, innerException) { }
    }
    
    /// <summary>
    /// License-related exceptions
    /// </summary>
    public class LicenseException : AlphaPTSException
    {
        public LicenseException(string message) : base(message, "LIC001") { }
        public LicenseException(string message, Exception innerException) : base(message, innerException) { }
    }
    
    /// <summary>
    /// Permission/Authorization exceptions
    /// </summary>
    public class PermissionException : AlphaPTSException
    {
        public string RequiredPermission { get; }
        
        public PermissionException(string message) : base(message, "PERM001") { }
        public PermissionException(string message, string requiredPermission) : base(message, "PERM001") 
        { 
            RequiredPermission = requiredPermission; 
        }
    }
    
    /// <summary>
    /// Plate recognition exceptions
    /// </summary>
    public class PlateRecognitionException : AlphaPTSException
    {
        public string PlateNumber { get; }
        
        public PlateRecognitionException(string message) : base(message, "PLT001") { }
        public PlateRecognitionException(string message, string plateNumber) : base(message, "PLT001") 
        { 
            PlateNumber = plateNumber; 
        }
    }
    
    /// <summary>
    /// Configuration exceptions
    /// </summary>
    public class ConfigurationException : AlphaPTSException
    {
        public string ConfigKey { get; }
        
        public ConfigurationException(string message) : base(message, "CFG001") { }
        public ConfigurationException(string message, string configKey) : base(message, "CFG001") 
        { 
            ConfigKey = configKey; 
        }
    }
}
