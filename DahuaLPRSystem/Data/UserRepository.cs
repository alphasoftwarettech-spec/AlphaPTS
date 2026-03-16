using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using AlphaPTS.Models;

namespace AlphaPTS.Data
{
    public class UserRepository
    {
        private readonly DatabaseHelper _db;

        public UserRepository(DatabaseHelper db)
        {
            _db = db;
        }

        public List<User> GetAll()
        {
            const string query = @"
SELECT  u.ID,
        u.KullaniciAdi,
        u.Sifre,
        u.AdSoyad,
        u.Email,
        u.Aktif,
        u.OlusturmaTarihi,
        u.SonGiris,
        r.ID  AS RoleId,
        r.RolAdi
FROM    TabloKullanici u
LEFT JOIN TabloKullaniciRolleri ur 
       ON ur.KullaniciID = u.ID AND ur.Aktif = 1
LEFT JOIN TabloRoller r
       ON r.ID = ur.RolID
ORDER BY u.ID;";

            var dt = _db.ExecuteQuery(query);
            var list = new List<User>();

            foreach (DataRow row in dt.Rows)
            {
                var user = new User
                {
                    Id = Convert.ToInt32(row["ID"]),
                    Username = row["KullaniciAdi"].ToString(),
                    PasswordHash = row["Sifre"] == DBNull.Value ? null : row["Sifre"].ToString(),
                    FullName = row["AdSoyad"] == DBNull.Value ? null : row["AdSoyad"].ToString(),
                    Email = row["Email"] == DBNull.Value ? null : row["Email"].ToString(),
                    Phone = null,
                    IsActive = row["Aktif"] != DBNull.Value && Convert.ToBoolean(row["Aktif"]),
                    LastLogin = row["SonGiris"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["SonGiris"]),
                    CreatedDate = row["OlusturmaTarihi"] == DBNull.Value
                        ? DateTime.MinValue
                        : Convert.ToDateTime(row["OlusturmaTarihi"]),
                    CreatedBy = null,
                    UpdatedDate = null,
                    RoleId = row.Table.Columns.Contains("RoleId") && row["RoleId"] != DBNull.Value
                        ? (int?)Convert.ToInt32(row["RoleId"])
                        : null,
                    RoleName = row.Table.Columns.Contains("RolAdi") && row["RolAdi"] != DBNull.Value
                        ? row["RolAdi"].ToString()
                        : null
                };

                list.Add(user);
            }

            return list;
        }

        public User GetByUsername(string username)
        {
            if (string.IsNullOrEmpty(username))
                return null;

            const string query = @"
SELECT  u.ID,
        u.KullaniciAdi,
        u.Sifre,
        u.AdSoyad,
        u.Email,
        u.Aktif,
        u.OlusturmaTarihi,
        u.SonGiris,
        r.ID  AS RoleId,
        r.RolAdi
FROM    TabloKullanici u
LEFT JOIN TabloKullaniciRolleri ur 
       ON ur.KullaniciID = u.ID AND ur.Aktif = 1
LEFT JOIN TabloRoller r
       ON r.ID = ur.RolID
WHERE u.KullaniciAdi = @Username;";

            var dt = _db.ExecuteQuery(query, new SqlParameter("@Username", username));
            if (dt.Rows.Count == 0)
                return null;

            var row = dt.Rows[0];
            return new User
            {
                Id = Convert.ToInt32(row["ID"]),
                Username = row["KullaniciAdi"].ToString(),
                PasswordHash = row["Sifre"] == DBNull.Value ? null : row["Sifre"].ToString(),
                FullName = row["AdSoyad"] == DBNull.Value ? null : row["AdSoyad"].ToString(),
                Email = row["Email"] == DBNull.Value ? null : row["Email"].ToString(),
                Phone = null,
                IsActive = row["Aktif"] != DBNull.Value && Convert.ToBoolean(row["Aktif"]),
                LastLogin = row["SonGiris"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["SonGiris"]),
                CreatedDate = row["OlusturmaTarihi"] == DBNull.Value
                    ? DateTime.MinValue
                    : Convert.ToDateTime(row["OlusturmaTarihi"]),
                CreatedBy = null,
                UpdatedDate = null,
                RoleId = row.Table.Columns.Contains("RoleId") && row["RoleId"] != DBNull.Value
                    ? (int?)Convert.ToInt32(row["RoleId"])
                    : null,
                RoleName = row.Table.Columns.Contains("RolAdi") && row["RolAdi"] != DBNull.Value
                    ? row["RolAdi"].ToString()
                    : null
            };
        }

        public User ValidateLogin(string username, string plainPassword)
        {
            var user = GetByUsername(username);
            if (user == null || !user.IsActive)
                return null;

            var hash = HashPassword(plainPassword);
            if (string.IsNullOrEmpty(hash) || !string.Equals(user.PasswordHash, hash, StringComparison.OrdinalIgnoreCase))
                return null;

            return user;
        }

        public DataTable GetRoles()
        {
            const string query = @"
SELECT ID as Id, RolAdi as RoleName
FROM TabloRoller
WHERE Aktif = 1
ORDER BY ID;";

            return _db.ExecuteQuery(query);
        }

        public HashSet<string> GetRolePermissionKeys(int roleId)
        {
            const string query = @"
SELECT p.YetkiAnahtari
FROM TabloRolYetkileri rp
INNER JOIN TabloYetkiler p ON p.ID = rp.YetkiID
WHERE rp.RolID = @RoleId AND rp.Aktif = 1 AND p.Aktif = 1;";

            var dt = _db.ExecuteQuery(query, new SqlParameter("@RoleId", roleId));
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (DataRow row in dt.Rows)
            {
                if (row["YetkiAnahtari"] != DBNull.Value)
                    set.Add(row["YetkiAnahtari"].ToString());
            }

            return set;
        }

        public void UpdateRolePermissions(int roleId, IEnumerable<string> permissionKeys)
        {
            if (roleId <= 0)
                return;

            var keys = permissionKeys == null
                ? new List<string>()
                : new List<string>(new HashSet<string>(permissionKeys, StringComparer.OrdinalIgnoreCase));

            const string deleteQuery = "DELETE FROM TabloRolYetkileri WHERE RolID = @RoleId;";
            _db.ExecuteNonQuery(deleteQuery, new SqlParameter("@RoleId", roleId));

            if (keys.Count == 0)
                return;

            const string insertQuery = @"
INSERT INTO TabloRolYetkileri (RolID, YetkiID, Aktif)
SELECT @RoleId, p.ID, 1
FROM TabloYetkiler p
WHERE p.YetkiAnahtari = @PermissionKey;";

            foreach (var key in keys)
            {
                if (string.IsNullOrEmpty(key))
                    continue;

                var parameters = new[]
                {
                    new SqlParameter("@RoleId", roleId),
                    new SqlParameter("@PermissionKey", key)
                };

                _db.ExecuteNonQuery(insertQuery, parameters);
            }
        }

        public bool UsernameExists(string username, int? excludeUserId = null)
        {
            const string query = @"
SELECT COUNT(1)
FROM TabloKullanici
WHERE KullaniciAdi = @Username
  AND (@ExcludeId IS NULL OR ID <> @ExcludeId);";

            var parameters = new[]
            {
                new SqlParameter("@Username", username),
                new SqlParameter("@ExcludeId", (object)excludeUserId ?? DBNull.Value)
            };

            var result = _db.ExecuteScalar(query, parameters);
            return result != null && Convert.ToInt32(result) > 0;
        }

        public int Add(User user, string plainPassword, int createdBy)
        {
            const string insertUserQuery = @"
INSERT INTO TabloKullanici
    (KullaniciAdi, Sifre, AdSoyad, Email, Aktif, OlusturmaTarihi)
VALUES
    (@Username, @PasswordHash, @FullName, @Email, @IsActive, GETDATE());
SELECT CAST(SCOPE_IDENTITY() AS int);";

            var passwordHash = string.IsNullOrEmpty(plainPassword)
                ? null
                : HashPassword(plainPassword);

            var parameters = new[]
            {
                new SqlParameter("@Username", user.Username),
                new SqlParameter("@PasswordHash", (object)passwordHash ?? DBNull.Value),
                new SqlParameter("@FullName", (object)user.FullName ?? DBNull.Value),
                new SqlParameter("@Email", (object)user.Email ?? DBNull.Value),
                new SqlParameter("@IsActive", user.IsActive)
            };

            var newIdObj = _db.ExecuteScalar(insertUserQuery, parameters);
            var newId = newIdObj != null ? Convert.ToInt32(newIdObj) : 0;

            if (newId > 0 && user.RoleId.HasValue)
            {
                AssignRole(newId, user.RoleId.Value, createdBy);
            }

            return newId;
        }

        public void Update(User user, string plainPassword, int updatedBy)
        {
            var updateUserQuery = @"
UPDATE TabloKullanici
SET KullaniciAdi = @Username,
    AdSoyad = @FullName,
    Email = @Email,
    Aktif = @IsActive
{0}
WHERE ID = @Id;";

            string passwordPart = string.Empty;
            var parameters = new List<SqlParameter>
            {
                new SqlParameter("@Username", user.Username),
                new SqlParameter("@FullName", (object)user.FullName ?? DBNull.Value),
                new SqlParameter("@Email", (object)user.Email ?? DBNull.Value),
                new SqlParameter("@IsActive", user.IsActive),
                new SqlParameter("@Id", user.Id)
            };

            if (!string.IsNullOrEmpty(plainPassword))
            {
                passwordPart = ", Sifre = @PasswordHash";
                parameters.Add(new SqlParameter("@PasswordHash", HashPassword(plainPassword)));
            }

            updateUserQuery = string.Format(updateUserQuery, passwordPart);

            _db.ExecuteNonQuery(updateUserQuery, parameters.ToArray());

            UpdateRole(user.Id, user.RoleId, updatedBy);
        }

        public void Delete(int userId, int updatedBy)
        {
            const string deactivateUserQuery = @"
UPDATE TabloKullanici
SET Aktif = 0
WHERE ID = @Id;";

            _db.ExecuteNonQuery(deactivateUserQuery, new SqlParameter("@Id", userId));

            const string deactivateRolesQuery = @"
UPDATE TabloKullaniciRolleri
SET Aktif = 0
WHERE KullaniciID = @UserId;";

            _db.ExecuteNonQuery(deactivateRolesQuery, new SqlParameter("@UserId", userId));
        }

        private void AssignRole(int userId, int roleId, int assignedBy)
        {
            const string insertRoleQuery = @"
INSERT INTO TabloKullaniciRolleri (KullaniciID, RolID, AtanmaTarihi, AtayanKullaniciID, Aktif)
VALUES (@UserId, @RoleId, GETDATE(), @AssignedBy, 1);";

            var parameters = new[]
            {
                new SqlParameter("@UserId", userId),
                new SqlParameter("@RoleId", roleId),
                new SqlParameter("@AssignedBy", assignedBy)
            };

            _db.ExecuteNonQuery(insertRoleQuery, parameters);
        }

        private void UpdateRole(int userId, int? roleId, int updatedBy)
        {
            const string deactivateQuery = @"
UPDATE TabloKullaniciRolleri
SET Aktif = 0
WHERE KullaniciID = @UserId;";

            _db.ExecuteNonQuery(deactivateQuery, new SqlParameter("@UserId", userId));

            if (roleId.HasValue)
            {
                AssignRole(userId, roleId.Value, updatedBy);
            }
        }

        public void ChangePassword(int userId, string newPlainPassword)
        {
            if (userId <= 0 || string.IsNullOrEmpty(newPlainPassword))
                return;

            var hash = HashPassword(newPlainPassword);
            const string query = @"
UPDATE TabloKullanici 
SET Sifre = @PasswordHash 
WHERE ID = @Id;";

            var parameters = new[]
            {
                new SqlParameter("@PasswordHash", (object)hash ?? DBNull.Value),
                new SqlParameter("@Id", userId)
            };

            _db.ExecuteNonQuery(query, parameters);
        }

        private static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                return null;

            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes(password);
                var hashBytes = sha.ComputeHash(bytes);
                return BitConverter.ToString(hashBytes).Replace("-", string.Empty).ToLowerInvariant();
            }
        }
    }
}
