using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;

namespace AlphaPTS.Data
{
    /// <summary>
    /// Database helper class for SQL Server operations
    /// Handles connection management, query execution, and schema migrations
    /// </summary>
    public class DatabaseHelper
    {
        private readonly string _connectionString;

        /// <summary>
        /// Gets the current database connection string
        /// </summary>
        public string ConnectionString => _connectionString;

        /// <summary>
        /// Initializes DatabaseHelper with connection string from configuration
        /// </summary>
        public DatabaseHelper()
        {
            _connectionString = ConfigurationManager.ConnectionStrings["AlphaPTS"]?.ConnectionString 
                ?? "Server=localhost;Database=AlphaPTS;Integrated Security=true;";
            RunMigrations();
        }

        /// <summary>
        /// Initializes DatabaseHelper with specified connection string
        /// </summary>
        /// <param name="connectionString">SQL Server connection string</param>
        public DatabaseHelper(string connectionString)
        {
            _connectionString = connectionString;
            RunMigrations();
        }

        /// <summary>
        /// Creates a new SQL connection
        /// </summary>
        /// <returns>New SqlConnection instance</returns>
        public SqlConnection GetConnection()
        {
            return new SqlConnection(_connectionString);
        }

        /// <summary>
        /// Tests database connectivity
        /// </summary>
        /// <returns>true if connection successful, false otherwise</returns>
        public bool TestConnection()
        {
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    return true;
                }
            }
            catch (SqlException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        /// <summary>
        /// Executes a non-query SQL command (INSERT, UPDATE, DELETE)
        /// </summary>
        /// <param name="query">SQL command text</param>
        /// <param name="parameters">Query parameters</param>
        /// <returns>Number of rows affected</returns>
        /// <exception cref="TimeoutException">Thrown if operation times out</exception>
        /// <exception cref="InvalidOperationException">Thrown if database error occurs</exception>
        public int ExecuteNonQuery(string query, params SqlParameter[] parameters)
        {
            try
            {
                using (var conn = GetConnection())
                using (var cmd = new SqlCommand(query, conn))
                {
                    if (parameters != null)
                        cmd.Parameters.AddRange(parameters);

                    conn.Open();
                    return cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException sqlEx) when (sqlEx.Number == -2)
            {
                throw new TimeoutException("Database operation timed out.", sqlEx);
            }
            catch (SqlException sqlEx)
            {
                throw new InvalidOperationException($"Database error {sqlEx.Number}: {sqlEx.Message}", sqlEx);
            }
            catch (InvalidOperationException)
            {
                throw;
            }
        }

        /// <summary>
        /// Executes a query and returns a single scalar value
        /// </summary>
        /// <param name="query">SQL query text</param>
        /// <param name="parameters">Query parameters</param>
        /// <returns>First column of first row result</returns>
        /// <exception cref="TimeoutException">Thrown if operation times out</exception>
        /// <exception cref="InvalidOperationException">Thrown if database error occurs</exception>
        public object ExecuteScalar(string query, params SqlParameter[] parameters)
        {
            try
            {
                using (var conn = GetConnection())
                using (var cmd = new SqlCommand(query, conn))
                {
                    if (parameters != null)
                        cmd.Parameters.AddRange(parameters);

                    conn.Open();
                    return cmd.ExecuteScalar();
                }
            }
            catch (SqlException sqlEx) when (sqlEx.Number == -2)
            {
                throw new TimeoutException("Database operation timed out.", sqlEx);
            }
            catch (SqlException sqlEx)
            {
                throw new InvalidOperationException($"Database error {sqlEx.Number}: {sqlEx.Message}", sqlEx);
            }
        }

        /// <summary>
        /// Executes a query and returns results as DataTable
        /// </summary>
        /// <param name="query">SQL query text</param>
        /// <param name="parameters">Query parameters</param>
        /// <returns>DataTable with query results</returns>
        /// <exception cref="TimeoutException">Thrown if operation times out</exception>
        /// <exception cref="InvalidOperationException">Thrown if database error occurs</exception>
        public DataTable ExecuteQuery(string query, params SqlParameter[] parameters)
        {
            try
            {
                using (var conn = GetConnection())
                using (var cmd = new SqlCommand(query, conn))
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    if (parameters != null)
                        cmd.Parameters.AddRange(parameters);

                    var dt = new DataTable();
                    adapter.Fill(dt);
                    return dt;
                }
            }
            catch (SqlException sqlEx) when (sqlEx.Number == -2)
            {
                throw new TimeoutException("Database operation timed out.", sqlEx);
            }
            catch (SqlException sqlEx)
            {
                throw new InvalidOperationException($"Database error {sqlEx.Number}: {sqlEx.Message}", sqlEx);
            }
        }

        /// <summary>
        /// Executes a query and maps results using provided mapper function
        /// </summary>
        /// <typeparam name="T">Result type</typeparam>
        /// <param name="query">SQL query text</param>
        /// <param name="mapper">Function to map SqlDataReader to T</param>
        /// <param name="parameters">Query parameters</param>
        /// <returns>First mapped result or default</returns>
        /// <exception cref="TimeoutException">Thrown if operation times out</exception>
        /// <exception cref="InvalidOperationException">Thrown if database error occurs</exception>
        public T ExecuteReader<T>(string query, Func<SqlDataReader, T> mapper, params SqlParameter[] parameters)
        {
            try
            {
                using (var conn = GetConnection())
                using (var cmd = new SqlCommand(query, conn))
                {
                    if (parameters != null)
                        cmd.Parameters.AddRange(parameters);

                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                            return mapper(reader);
                    }
                }
                return default(T);
            }
            catch (SqlException sqlEx) when (sqlEx.Number == -2)
            {
                throw new TimeoutException("Database operation timed out.", sqlEx);
            }
            catch (SqlException sqlEx)
            {
                throw new InvalidOperationException($"Database error {sqlEx.Number}: {sqlEx.Message}", sqlEx);
            }
        }

        private void RunMigrations()
        {
            try
            {
                AddMissingColumns();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Migration hatası: {ex.Message}");
                // Hata olsa bile uygulamaya devam et
            }
        }

        private void AddMissingColumns()
        {
            using (var conn = GetConnection())
            {
                conn.Open();
                
                // Cameras tablosuna sütun ekle
                AddColumnsToTable(conn, "Cameras", new[]
                {
                    ("HotKey", "NVARCHAR(10) DEFAULT ''")
                });
                
                // Eski tetik sütunlarını kaldır
                RemoveColumnsFromTable(conn, "Cameras", new[]
                {
                    "TriggerEndpoint",
                    "TriggerRelayChannel",
                    "TriggerMethod",
                    "ManualTriggerEnabled"
                });
                
                // Plates tablosuna sütun ekle
                AddColumnsToTable(conn, "Plates", new[]
                {
                    ("OwnerSurname", "NVARCHAR(100)"),
                    ("CreatedBy", "INT"),
                    ("BlacklistLevel", "INT DEFAULT 0"),
                    ("BlacklistScenario", "NVARCHAR(50)"),
                    ("BlacklistReason", "NVARCHAR(200)"),
                    ("SoundActive", "BIT DEFAULT 0")
                });
                
                // dbo.Blacklist tablosuna sütun ekle
                AddColumnsToTable(conn, "Blacklist", new[]
                {
                    ("OwnerName", "NVARCHAR(100)"),
                    ("OwnerSurname", "NVARCHAR(100)"),
                    ("Level", "INT DEFAULT 0"),
                    ("Scenario", "NVARCHAR(50)"),
                    ("Reason", "NVARCHAR(200)"),
                    ("SoundActive", "BIT DEFAULT 0"),
                    ("CreatedDate", "DATETIME DEFAULT GETDATE()")
                });
            }
        }

        private void AddColumnsToTable(SqlConnection conn, string tableName, (string name, string type)[] columns)
        {
            foreach (var (columnName, columnType) in columns)
            {
                try
                {
                    // Sütunun var olup olmadığını kontrol et
                    string checkQuery = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @TableName AND COLUMN_NAME = @ColumnName";
                    
                    using (var cmd = new SqlCommand(checkQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@TableName", tableName);
                        cmd.Parameters.AddWithValue("@ColumnName", columnName);
                        var result = cmd.ExecuteScalar();
                        int columnExists = (result != null) ? Convert.ToInt32(result) : 0;

                        if (columnExists == 0)
                        {
                            // Sütun yoksa ekle
                            string alterQuery = $"ALTER TABLE [{tableName}] ADD [{columnName}] {columnType}";
                            
                            using (var alterCmd = new SqlCommand(alterQuery, conn))
                            {
                                alterCmd.ExecuteNonQuery();
                                System.Diagnostics.Debug.WriteLine($"✓ {tableName}.{columnName} eklendi");
                            }
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"✓ {tableName}.{columnName} zaten var");
                        }
                    }
                }
                catch (SqlException sqlEx)
                {
                    System.Diagnostics.Debug.WriteLine($"✗ SQL Hatası ({tableName}.{columnName}): {sqlEx.Message}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"✗ Hatası ({tableName}.{columnName}): {ex.Message}");
                }
            }
        }

        private void RemoveColumnsFromTable(SqlConnection conn, string tableName, string[] columnNames)
        {
            foreach (var columnName in columnNames)
            {
                try
                {
                    // Sütunun var olup olmadığını kontrol et
                    string checkQuery = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @TableName AND COLUMN_NAME = @ColumnName";
                    
                    using (var cmd = new SqlCommand(checkQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@TableName", tableName);
                        cmd.Parameters.AddWithValue("@ColumnName", columnName);
                        var result = cmd.ExecuteScalar();
                        int columnExists = (result != null) ? Convert.ToInt32(result) : 0;

                        if (columnExists > 0)
                        {
                            // Sütun varsa sil
                            string alterQuery = $"ALTER TABLE [{tableName}] DROP COLUMN [{columnName}]";
                            
                            using (var alterCmd = new SqlCommand(alterQuery, conn))
                            {
                                alterCmd.ExecuteNonQuery();
                                System.Diagnostics.Debug.WriteLine($"✓ {tableName}.{columnName} silindi");
                            }
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"✓ {tableName}.{columnName} zaten yok");
                        }
                    }
                }
                catch (SqlException sqlEx)
                {
                    System.Diagnostics.Debug.WriteLine($"✗ SQL Hatası ({tableName}.{columnName}): {sqlEx.Message}");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"✗ Hatası ({tableName}.{columnName}): {ex.Message}");
                }
            }
        }
    }
}
