using System;
using System.Collections.Generic;
using AlphaPTS.Models;

namespace AlphaPTS.Core.Interfaces
{
    /// <summary>
    /// Camera data repository interface
    /// </summary>
    public interface ICameraRepository
    {
        List<Camera> GetAll();
        List<Camera> GetActive();
        Camera GetById(int id);
        void Add(Camera camera);
        void Update(Camera camera);
        void Delete(int id);
        void UpdateConnectionStatus(int id, bool isConnected);
    }

    /// <summary>
    /// Plate (License Plate) data repository interface
    /// </summary>
    public interface IPlateRepository : IRepository<Plate>
    {
        Plate GetByPlateNumber(string plateNumber);
        List<Plate> GetAllActive();
        List<Plate> FindByOwnerName(string ownerName);
        int GetCountByType(string plateType);
        List<Plate> GetRecent(int count);
    }

    /// <summary>
    /// Quota (Parking quota/limit) data repository interface
    /// </summary>
    public interface IQuotaRepository : IRepository<Quota>
    {
        Quota GetByGroupId(int groupId);
        List<Quota> GetAllActive();
        bool UpdateQuota(int groupId, int newCapacity);
    }

    /// <summary>
    /// Access log repository interface
    /// </summary>
    public interface IAccessLogRepository : IRepository<AccessLog>
    {
        List<AccessLog> GetByPlateNumber(string plateNumber, DateTime? fromDate = null, DateTime? toDate = null);
        List<AccessLog> GetByDateRange(DateTime fromDate, DateTime toDate);
        List<AccessLog> GetRecent(int count);
        int GetCountByEventType(string eventType);
    }

    /// <summary>
    /// Unknown vehicle repository interface
    /// </summary>
    public interface IUnknownVehicleRepository : IRepository<UnknownVehicle>
    {
        List<UnknownVehicle> GetByDateRange(DateTime fromDate, DateTime toDate);
        List<UnknownVehicle> GetRecent(int count);
        int GetCountByDirection(string direction);
    }

    /// <summary>
    /// User repository interface
    /// </summary>
    public interface IUserRepository : IRepository<User>
    {
        User GetByUsername(string username);
        bool VerifyPassword(string username, string password);
        List<User> GetAllActive();
        void UpdateLastLogin(int userId);
    }

    /// <summary>
    /// Geçiş Grubu (Access Group) repository interface
    /// </summary>
    public interface IAccessGroupRepository : IRepository<AccessGroup>
    {
        AccessGroup GetByName(string name);
        List<AccessGroup> GetAllActive();
    }
}
