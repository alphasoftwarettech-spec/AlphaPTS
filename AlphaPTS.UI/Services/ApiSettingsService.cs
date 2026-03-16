using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;

namespace AlphaPTS.UI.Services
{
    public class ApiSettingsService
    {
        private readonly string _baseUrl;
        private readonly string _authToken;
        private readonly HttpClient _httpClient;

        public ApiSettingsService(string baseUrl, string authToken)
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _authToken = authToken;
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {authToken}");
        }

        /// <summary>
        /// Tüm ayarları getir
        /// </summary>
        public async Task<List<SettingDto>> GetAllSettingsAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/settings");
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<List<SettingDto>>(json);
            }
            catch (HttpRequestException ex)
            {
                MessageBox.Show($"Network error - Settings could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return new List<SettingDto>();
            }
            catch (JsonSerializationException ex)
            {
                MessageBox.Show($"JSON parse error - Settings could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return new List<SettingDto>();
            }
            catch (TaskCanceledException ex)
            {
                MessageBox.Show($"Request timeout - Settings could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return new List<SettingDto>();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unexpected error - Settings could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return new List<SettingDto>();
            }
        }

        /// <summary>
        /// Kategoriye göre ayarları getir
        /// </summary>
        public async Task<List<SettingDto>> GetSettingsByCategoryAsync(string category)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/settings/category/{category}");
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<List<SettingDto>>(json);
            }
            catch (HttpRequestException ex)
            {
                MessageBox.Show($"Network error - Category settings could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return new List<SettingDto>();
            }
            catch (JsonSerializationException ex)
            {
                MessageBox.Show($"JSON parse error - Category settings could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return new List<SettingDto>();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unexpected error - Category settings could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return new List<SettingDto>();
            }
        }

        /// <summary>
        /// Belirli bir ayarı getir
        /// </summary>
        public async Task<SettingDto> GetSettingAsync(string settingKey)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/settings/{settingKey}");
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<SettingDto>(json);
            }
            catch (HttpRequestException)
            {
                return null;
            }
            catch (JsonSerializationException)
            {
                return null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Ayarı güncelle
        /// </summary>
        public async Task<bool> UpdateSettingAsync(string settingKey, string settingValue)
        {
            try
            {
                var request = new { SettingValue = settingValue };
                var json = JsonConvert.SerializeObject(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PutAsync($"{_baseUrl}/api/settings/{settingKey}", content);
                response.EnsureSuccessStatusCode();
                return true;
            }
            catch (HttpRequestException ex)
            {
                MessageBox.Show($"Network error - Setting could not be updated: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            catch (JsonSerializationException ex)
            {
                MessageBox.Show($"JSON serialization error - Setting could not be updated: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unexpected error - Setting could not be updated: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        /// <summary>
        /// Sistem bilgisi getir
        /// </summary>
        public async Task<SystemInfoDto> GetSystemInfoAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/settings/system/info");
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<SystemInfoDto>(json);
            }
            catch (HttpRequestException ex)
            {
                MessageBox.Show($"Network error - System info could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
            catch (JsonSerializationException ex)
            {
                MessageBox.Show($"JSON parse error - System info could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unexpected error - System info could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }

        /// <summary>
        /// Resimlerin sunucu yolunu getir
        /// </summary>
        public async Task<ImagesPathDto> GetImagesPathAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/api/settings/images/path");
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<ImagesPathDto>(json);
            }
            catch (HttpRequestException ex)
            {
                MessageBox.Show($"Network error - Image path could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
            catch (JsonSerializationException ex)
            {
                MessageBox.Show($"JSON parse error - Image path could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unexpected error - Image path could not be retrieved: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }
    }

    // DTOs
    public class SettingDto
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("settingKey")]
        public string SettingKey { get; set; }

        [JsonProperty("settingValue")]
        public string SettingValue { get; set; }

        [JsonProperty("category")]
        public string Category { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("isActive")]
        public bool IsActive { get; set; }

        [JsonProperty("createdAt")]
        public DateTime CreatedAt { get; set; }

        [JsonProperty("updatedAt")]
        public DateTime? UpdatedAt { get; set; }
    }

    public class SystemInfoDto
    {
        [JsonProperty("serverName")]
        public string ServerName { get; set; }

        [JsonProperty("serverVersion")]
        public string ServerVersion { get; set; }

        [JsonProperty("databaseName")]
        public string DatabaseName { get; set; }

        [JsonProperty("imagesPath")]
        public string ImagesPath { get; set; }

        [JsonProperty("currentTime")]
        public DateTime CurrentTime { get; set; }

        [JsonProperty("activeCameras")]
        public int ActiveCameras { get; set; }

        [JsonProperty("totalSubscribers")]
        public int TotalSubscribers { get; set; }

        [JsonProperty("totalAccessLogs")]
        public int TotalAccessLogs { get; set; }
    }

    public class ImagesPathDto
    {
        [JsonProperty("imagesPath")]
        public string ImagesPath { get; set; }

        [JsonProperty("isAccessible")]
        public bool IsAccessible { get; set; }
    }
}
