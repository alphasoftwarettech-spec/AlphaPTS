using System;
using System.Collections.Generic;

namespace AlphaPTS.Core.Interfaces
{
    /// <summary>
    /// Generic repository interface for data access
    /// </summary>
    public interface IRepository<T> where T : class
    {
        /// <summary>
        /// Get entity by ID
        /// </summary>
        T GetById(int id);
        
        /// <summary>
        /// Get all entities
        /// </summary>
        IEnumerable<T> GetAll();
        
        /// <summary>
        /// Add new entity
        /// </summary>
        int Add(T entity);
        
        /// <summary>
        /// Update existing entity
        /// </summary>
        bool Update(T entity);
        
        /// <summary>
        /// Delete entity by ID
        /// </summary>
        bool Delete(int id);
        
        /// <summary>
        /// Check if entity exists
        /// </summary>
        bool Exists(int id);
        
        /// <summary>
        /// Get count of entities
        /// </summary>
        int Count();
    }
    
    /// <summary>
    /// Extended repository with query support
    /// </summary>
    public interface IQueryableRepository<T> : IRepository<T> where T : class
    {
        /// <summary>
        /// Find entities matching a predicate
        /// </summary>
        IEnumerable<T> Find(Func<T, bool> predicate);
        
        /// <summary>
        /// Get first entity matching predicate or null
        /// </summary>
        T FirstOrDefault(Func<T, bool> predicate);
    }
}
