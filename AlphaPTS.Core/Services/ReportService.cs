using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AlphaPTS.Core.Infrastructure;

namespace AlphaPTS.Core.Services
{
    public class ReportService
    {
        private readonly IFileLogger _logger;
        private readonly EmailService _emailService;

        public ReportService(IFileLogger logger, EmailService emailService)
        {
            _logger = logger;
            _emailService = emailService;
        }

        public async Task<bool> SendDailyReportAsync(string toEmail, DailyReportData reportData)
        {
            try
            {
                var subject = $"AlphaPTS Günlük Rapor - {reportData.Date:dd.MM.yyyy}";
                var body = GenerateDailyReportHtml(reportData);

                return await _emailService.SendEmailAsync(toEmail, subject, body, isHtml: true);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send daily report: {ex.Message}", ex);
                return false;
            }
        }

        public async Task<bool> SendWeeklyReportAsync(string toEmail, WeeklyReportData reportData)
        {
            try
            {
                var subject = $"AlphaPTS Haftalık Rapor - {reportData.StartDate:dd.MM.yyyy} - {reportData.EndDate:dd.MM.yyyy}";
                var body = GenerateWeeklyReportHtml(reportData);

                return await _emailService.SendEmailAsync(toEmail, subject, body, isHtml: true);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send weekly report: {ex.Message}", ex);
                return false;
            }
        }

        public async Task<bool> SendMonthlyReportAsync(string toEmail, MonthlyReportData reportData)
        {
            try
            {
                var subject = $"AlphaPTS Aylık Rapor - {reportData.Month:MMMM yyyy}";
                var body = GenerateMonthlyReportHtml(reportData);

                return await _emailService.SendEmailAsync(toEmail, subject, body, isHtml: true);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send monthly report: {ex.Message}", ex);
                return false;
            }
        }

        private string GenerateDailyReportHtml(DailyReportData data)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html>");
            sb.AppendLine("<head>");
            sb.AppendLine("<meta charset='utf-8'>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: Arial, sans-serif; margin: 20px; }");
            sb.AppendLine("h1 { color: #2c3e50; }");
            sb.AppendLine("table { border-collapse: collapse; width: 100%; margin-top: 20px; }");
            sb.AppendLine("th, td { border: 1px solid #ddd; padding: 12px; text-align: left; }");
            sb.AppendLine("th { background-color: #3498db; color: white; }");
            sb.AppendLine("tr:nth-child(even) { background-color: #f2f2f2; }");
            sb.AppendLine(".summary { background-color: #ecf0f1; padding: 15px; border-radius: 5px; margin: 20px 0; }");
            sb.AppendLine(".stat-box { display: inline-block; margin: 10px; padding: 15px; background: white; border-radius: 5px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); }");
            sb.AppendLine(".stat-label { font-size: 14px; color: #7f8c8d; }");
            sb.AppendLine(".stat-value { font-size: 24px; font-weight: bold; color: #2c3e50; }");
            sb.AppendLine("</style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");
            sb.AppendLine($"<h1>AlphaPTS Günlük Rapor</h1>");
            sb.AppendLine($"<p><strong>Tarih:</strong> {data.Date:dd.MM.yyyy dddd}</p>");
            
            sb.AppendLine("<div class='summary'>");
            sb.AppendLine("<h2>Özet İstatistikler</h2>");
            sb.AppendLine($"<div class='stat-box'><div class='stat-label'>Toplam Plaka</div><div class='stat-value'>{data.TotalPlates}</div></div>");
            sb.AppendLine($"<div class='stat-box'><div class='stat-label'>Kabul Edilen</div><div class='stat-value' style='color: #27ae60;'>{data.AcceptedPlates}</div></div>");
            sb.AppendLine($"<div class='stat-box'><div class='stat-label'>Reddedilen</div><div class='stat-value' style='color: #e74c3c;'>{data.RejectedPlates}</div></div>");
            sb.AppendLine($"<div class='stat-box'><div class='stat-label'>Kapasite Aşımı</div><div class='stat-value' style='color: #f39c12;'>{data.CapacityExceeded}</div></div>");
            sb.AppendLine("</div>");

            if (data.TopPlates != null && data.TopPlates.Any())
            {
                sb.AppendLine("<h2>En Çok Giriş Yapan Plakalar</h2>");
                sb.AppendLine("<table>");
                sb.AppendLine("<tr><th>Plaka</th><th>Giriş Sayısı</th><th>Son Giriş</th></tr>");
                foreach (var plate in data.TopPlates)
                {
                    sb.AppendLine($"<tr><td>{plate.PlateNumber}</td><td>{plate.Count}</td><td>{plate.LastEntry:HH:mm:ss}</td></tr>");
                }
                sb.AppendLine("</table>");
            }

            if (data.Alerts != null && data.Alerts.Any())
            {
                sb.AppendLine("<h2>Uyarılar</h2>");
                sb.AppendLine("<table>");
                sb.AppendLine("<tr><th>Zaman</th><th>Uyarı</th></tr>");
                foreach (var alert in data.Alerts)
                {
                    sb.AppendLine($"<tr><td>{alert.Time:HH:mm:ss}</td><td>{alert.Message}</td></tr>");
                }
                sb.AppendLine("</table>");
            }

            sb.AppendLine("<hr>");
            sb.AppendLine($"<p style='color: #7f8c8d; font-size: 12px;'>Bu rapor AlphaPTS sistemi tarafından otomatik olarak oluşturulmuştur. {DateTime.Now:dd.MM.yyyy HH:mm:ss}</p>");
            sb.AppendLine("</body>");
            sb.AppendLine("</html>");

            return sb.ToString();
        }

        private string GenerateWeeklyReportHtml(WeeklyReportData data)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html>");
            sb.AppendLine("<head>");
            sb.AppendLine("<meta charset='utf-8'>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: Arial, sans-serif; margin: 20px; }");
            sb.AppendLine("h1 { color: #2c3e50; }");
            sb.AppendLine("table { border-collapse: collapse; width: 100%; margin-top: 20px; }");
            sb.AppendLine("th, td { border: 1px solid #ddd; padding: 12px; text-align: left; }");
            sb.AppendLine("th { background-color: #3498db; color: white; }");
            sb.AppendLine("tr:nth-child(even) { background-color: #f2f2f2; }");
            sb.AppendLine(".summary { background-color: #ecf0f1; padding: 15px; border-radius: 5px; margin: 20px 0; }");
            sb.AppendLine(".stat-box { display: inline-block; margin: 10px; padding: 15px; background: white; border-radius: 5px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); }");
            sb.AppendLine(".stat-label { font-size: 14px; color: #7f8c8d; }");
            sb.AppendLine(".stat-value { font-size: 24px; font-weight: bold; color: #2c3e50; }");
            sb.AppendLine("</style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");
            sb.AppendLine($"<h1>AlphaPTS Haftalık Rapor</h1>");
            sb.AppendLine($"<p><strong>Dönem:</strong> {data.StartDate:dd.MM.yyyy} - {data.EndDate:dd.MM.yyyy}</p>");
            
            sb.AppendLine("<div class='summary'>");
            sb.AppendLine("<h2>Haftalık Özet</h2>");
            sb.AppendLine($"<div class='stat-box'><div class='stat-label'>Toplam Plaka</div><div class='stat-value'>{data.TotalPlates}</div></div>");
            sb.AppendLine($"<div class='stat-box'><div class='stat-label'>Günlük Ortalama</div><div class='stat-value'>{data.AverageDailyPlates:F0}</div></div>");
            sb.AppendLine($"<div class='stat-box'><div class='stat-label'>En Yoğun Gün</div><div class='stat-value'>{data.BusiestDay:dddd}</div></div>");
            sb.AppendLine($"<div class='stat-box'><div class='stat-label'>Kabul Oranı</div><div class='stat-value' style='color: #27ae60;'>{data.AcceptanceRate:F1}%</div></div>");
            sb.AppendLine("</div>");

            if (data.DailyBreakdown != null && data.DailyBreakdown.Any())
            {
                sb.AppendLine("<h2>Günlük Dağılım</h2>");
                sb.AppendLine("<table>");
                sb.AppendLine("<tr><th>Gün</th><th>Toplam</th><th>Kabul</th><th>Red</th><th>Kapasite Aşımı</th></tr>");
                foreach (var day in data.DailyBreakdown)
                {
                    sb.AppendLine($"<tr><td>{day.Date:dd.MM.yyyy dddd}</td><td>{day.Total}</td><td>{day.Accepted}</td><td>{day.Rejected}</td><td>{day.CapacityExceeded}</td></tr>");
                }
                sb.AppendLine("</table>");
            }

            sb.AppendLine("<hr>");
            sb.AppendLine($"<p style='color: #7f8c8d; font-size: 12px;'>Bu rapor AlphaPTS sistemi tarafından otomatik olarak oluşturulmuştur. {DateTime.Now:dd.MM.yyyy HH:mm:ss}</p>");
            sb.AppendLine("</body>");
            sb.AppendLine("</html>");

            return sb.ToString();
        }

        private string GenerateMonthlyReportHtml(MonthlyReportData data)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html>");
            sb.AppendLine("<head>");
            sb.AppendLine("<meta charset='utf-8'>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: Arial, sans-serif; margin: 20px; }");
            sb.AppendLine("h1 { color: #2c3e50; }");
            sb.AppendLine("table { border-collapse: collapse; width: 100%; margin-top: 20px; }");
            sb.AppendLine("th, td { border: 1px solid #ddd; padding: 12px; text-align: left; }");
            sb.AppendLine("th { background-color: #3498db; color: white; }");
            sb.AppendLine("tr:nth-child(even) { background-color: #f2f2f2; }");
            sb.AppendLine(".summary { background-color: #ecf0f1; padding: 15px; border-radius: 5px; margin: 20px 0; }");
            sb.AppendLine(".stat-box { display: inline-block; margin: 10px; padding: 15px; background: white; border-radius: 5px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); }");
            sb.AppendLine(".stat-label { font-size: 14px; color: #7f8c8d; }");
            sb.AppendLine(".stat-value { font-size: 24px; font-weight: bold; color: #2c3e50; }");
            sb.AppendLine("</style>");
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");
            sb.AppendLine($"<h1>AlphaPTS Aylık Rapor</h1>");
            sb.AppendLine($"<p><strong>Ay:</strong> {data.Month:MMMM yyyy}</p>");
            
            sb.AppendLine("<div class='summary'>");
            sb.AppendLine("<h2>Aylık Özet</h2>");
            sb.AppendLine($"<div class='stat-box'><div class='stat-label'>Toplam Plaka</div><div class='stat-value'>{data.TotalPlates}</div></div>");
            sb.AppendLine($"<div class='stat-box'><div class='stat-label'>Günlük Ortalama</div><div class='stat-value'>{data.AverageDailyPlates:F0}</div></div>");
            sb.AppendLine($"<div class='stat-box'><div class='stat-label'>Benzersiz Plaka</div><div class='stat-value'>{data.UniquePlates}</div></div>");
            sb.AppendLine($"<div class='stat-box'><div class='stat-label'>Kabul Oranı</div><div class='stat-value' style='color: #27ae60;'>{data.AcceptanceRate:F1}%</div></div>");
            sb.AppendLine("</div>");

            if (data.WeeklyBreakdown != null && data.WeeklyBreakdown.Any())
            {
                sb.AppendLine("<h2>Haftalık Dağılım</h2>");
                sb.AppendLine("<table>");
                sb.AppendLine("<tr><th>Hafta</th><th>Toplam</th><th>Kabul</th><th>Red</th><th>Ortalama/Gün</th></tr>");
                foreach (var week in data.WeeklyBreakdown)
                {
                    sb.AppendLine($"<tr><td>{week.WeekNumber}. Hafta</td><td>{week.Total}</td><td>{week.Accepted}</td><td>{week.Rejected}</td><td>{week.AveragePerDay:F0}</td></tr>");
                }
                sb.AppendLine("</table>");
            }

            sb.AppendLine("<hr>");
            sb.AppendLine($"<p style='color: #7f8c8d; font-size: 12px;'>Bu rapor AlphaPTS sistemi tarafından otomatik olarak oluşturulmuştur. {DateTime.Now:dd.MM.yyyy HH:mm:ss}</p>");
            sb.AppendLine("</body>");
            sb.AppendLine("</html>");

            return sb.ToString();
        }
    }

    public class DailyReportData
    {
        public DateTime Date { get; set; }
        public int TotalPlates { get; set; }
        public int AcceptedPlates { get; set; }
        public int RejectedPlates { get; set; }
        public int CapacityExceeded { get; set; }
        public List<TopPlateEntry> TopPlates { get; set; }
        public List<AlertEntry> Alerts { get; set; }
    }

    public class WeeklyReportData
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalPlates { get; set; }
        public double AverageDailyPlates { get; set; }
        public DateTime BusiestDay { get; set; }
        public double AcceptanceRate { get; set; }
        public List<DailyBreakdownEntry> DailyBreakdown { get; set; }
    }

    public class MonthlyReportData
    {
        public DateTime Month { get; set; }
        public int TotalPlates { get; set; }
        public double AverageDailyPlates { get; set; }
        public int UniquePlates { get; set; }
        public double AcceptanceRate { get; set; }
        public List<WeeklyBreakdownEntry> WeeklyBreakdown { get; set; }
    }

    public class TopPlateEntry
    {
        public string PlateNumber { get; set; }
        public int Count { get; set; }
        public DateTime LastEntry { get; set; }
    }

    public class AlertEntry
    {
        public DateTime Time { get; set; }
        public string Message { get; set; }
    }

    public class DailyBreakdownEntry
    {
        public DateTime Date { get; set; }
        public int Total { get; set; }
        public int Accepted { get; set; }
        public int Rejected { get; set; }
        public int CapacityExceeded { get; set; }
    }

    public class WeeklyBreakdownEntry
    {
        public int WeekNumber { get; set; }
        public int Total { get; set; }
        public int Accepted { get; set; }
        public int Rejected { get; set; }
        public double AveragePerDay { get; set; }
    }
}
