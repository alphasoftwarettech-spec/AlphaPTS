using System;
using System.Collections.Generic;
using System.Linq;
using AlphaPTS.Data;
using AlphaPTS.Models;

namespace AlphaPTS.Services
{
    /// <summary>
    /// Kullanıcı yetkilendirme kontrolü yapan servis
    /// </summary>
    public class AuthorizationService
    {
        private readonly UserRepository _userRepository;

        public AuthorizationService(UserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        /// <summary>
        /// Kullanıcının belirli bir yetkiye sahip olup olmadığını kontrol eder
        /// </summary>
        public bool HasPermission(User user, string permissionKey)
        {
            if (user == null || !user.IsActive || !user.RoleId.HasValue)
                return false;

            if (string.IsNullOrEmpty(permissionKey))
                return false;

            var permissions = _userRepository.GetRolePermissionKeys(user.RoleId.Value);
            return permissions.Contains(permissionKey, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Kullanıcının en az bir yetkiye sahip olup olmadığını kontrol eder
        /// </summary>
        public bool HasAnyPermission(User user, params string[] permissionKeys)
        {
            if (user == null || !user.IsActive || !user.RoleId.HasValue || permissionKeys == null || permissionKeys.Length == 0)
                return false;

            var userPermissions = _userRepository.GetRolePermissionKeys(user.RoleId.Value);
            return permissionKeys.Any(key => userPermissions.Contains(key, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Kullanıcının tüm yetkilere sahip olup olmadığını kontrol eder
        /// </summary>
        public bool HasAllPermissions(User user, params string[] permissionKeys)
        {
            if (user == null || !user.IsActive || !user.RoleId.HasValue || permissionKeys == null || permissionKeys.Length == 0)
                return false;

            var userPermissions = _userRepository.GetRolePermissionKeys(user.RoleId.Value);
            return permissionKeys.All(key => userPermissions.Contains(key, StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Forma erişim kontrolü
        /// </summary>
        public bool CanAccessForm(User user, string requiredPermissionKey)
        {
            return HasPermission(user, requiredPermissionKey);
        }

        /// <summary>
        /// İşleme erişim kontrolü (birden fazla yetki olabilir)
        /// </summary>
        public bool CanPerformAction(User user, params string[] requiredPermissionKeys)
        {
            return HasAnyPermission(user, requiredPermissionKeys);
        }
    }

    /// <summary>
    /// Yetkilendirme kısıtlaması için önceden tanımlanmış sabitler
    /// </summary>
    public static class PermissionKeys
    {
        // Abone Tanımlama
        public const string PLATE_VIEW = "PLATE_VIEW";
        public const string PLATE_ADD = "PLATE_ADD";
        public const string PLATE_EDIT = "PLATE_EDIT";
        public const string PLATE_DELETE = "PLATE_DELETE";

        // Karaliste
        public const string SCENARIO_ASSIGN = "SCENARIO_ASSIGN";
        public const string QUOTA_MANAGE = "QUOTA_MANAGE";

        // Geçiş Grubu / Blok Tanımlama
        public const string BARRIER_MANAGE = "BARRIER_MANAGE";

        // Kullanıcı Tanımlama
        public const string USER_VIEW = "USER_VIEW";
        public const string USER_ADD = "USER_ADD";
        public const string USER_EDIT = "USER_EDIT";
        public const string USER_DELETE = "USER_DELETE";
        public const string ROLE_ASSIGN = "ROLE_ASSIGN";

        // Raporlar
        public const string REPORT_VIEW = "REPORT_VIEW";
        public const string UNKNOWN_APPROVE = "UNKNOWN_APPROVE";

        // Kamera Tanımlama
        public const string CAMERA_VIEW = "CAMERA_VIEW";
        public const string CAMERA_MANAGE = "CAMERA_MANAGE";

        // Sistem Ayarları
        public const string SYSTEM_SETTINGS = "SYSTEM_SETTINGS";
        public const string SYSTEM_BACKUP = "SYSTEM_BACKUP";
        public const string LOG_VIEW = "LOG_VIEW";
        public const string LOG_EXPORT = "LOG_EXPORT";
    }
}
