using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using AlphaPTS.Core.Infrastructure;

namespace AlphaPTS.Core.Services
{
    public class EmailService
    {
        private readonly IFileLogger _logger;
        private string _smtpServer;
        private int _smtpPort;
        private string _smtpUsername;
        private string _smtpPassword;
        private bool _enableSsl;
        private string _fromEmail;
        private string _fromName;

        public EmailService(IFileLogger logger)
        {
            _logger = logger;
        }

        public void ConfigureSmtp(string server, int port, string username, string password, bool enableSsl, string fromEmail, string fromName)
        {
            _smtpServer = server;
            _smtpPort = port;
            _smtpUsername = username;
            _smtpPassword = password;
            _enableSsl = enableSsl;
            _fromEmail = fromEmail;
            _fromName = fromName;

            _logger.LogInfo($"SMTP configured: {server}:{port}, SSL: {enableSsl}");
        }

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true)
        {
            return await SendEmailAsync(new[] { toEmail }, subject, body, isHtml);
        }

        public async Task<bool> SendEmailAsync(IEnumerable<string> toEmails, string subject, string body, bool isHtml = true, IEnumerable<string> ccEmails = null, IEnumerable<string> bccEmails = null)
        {
            if (string.IsNullOrEmpty(_smtpServer))
            {
                _logger.LogError("SMTP not configured. Cannot send email.");
                return false;
            }

            try
            {
                using (var message = new MailMessage())
                {
                    message.From = new MailAddress(_fromEmail, _fromName);

                    foreach (var email in toEmails)
                    {
                        if (!string.IsNullOrWhiteSpace(email))
                        {
                            message.To.Add(email);
                        }
                    }

                    if (ccEmails != null)
                    {
                        foreach (var email in ccEmails)
                        {
                            if (!string.IsNullOrWhiteSpace(email))
                            {
                                message.CC.Add(email);
                            }
                        }
                    }

                    if (bccEmails != null)
                    {
                        foreach (var email in bccEmails)
                        {
                            if (!string.IsNullOrWhiteSpace(email))
                            {
                                message.Bcc.Add(email);
                            }
                        }
                    }

                    if (message.To.Count == 0)
                    {
                        _logger.LogError("No valid recipient email addresses provided.");
                        return false;
                    }

                    message.Subject = subject;
                    message.Body = body;
                    message.IsBodyHtml = isHtml;

                    using (var client = new SmtpClient(_smtpServer, _smtpPort))
                    {
                        client.EnableSsl = _enableSsl;
                        client.Credentials = new NetworkCredential(_smtpUsername, _smtpPassword);
                        client.Timeout = 30000;

                        await client.SendMailAsync(message);
                        _logger.LogInfo($"Email sent successfully to {string.Join(", ", toEmails)}");
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send email: {ex.Message}", ex);
                return false;
            }
        }

        public async Task<bool> SendEmailWithAttachmentAsync(string toEmail, string subject, string body, string attachmentPath, bool isHtml = true)
        {
            return await SendEmailWithAttachmentsAsync(new[] { toEmail }, subject, body, new[] { attachmentPath }, isHtml);
        }

        public async Task<bool> SendEmailWithAttachmentsAsync(IEnumerable<string> toEmails, string subject, string body, IEnumerable<string> attachmentPaths, bool isHtml = true)
        {
            if (string.IsNullOrEmpty(_smtpServer))
            {
                _logger.LogError("SMTP not configured. Cannot send email.");
                return false;
            }

            try
            {
                using (var message = new MailMessage())
                {
                    message.From = new MailAddress(_fromEmail, _fromName);

                    foreach (var email in toEmails)
                    {
                        if (!string.IsNullOrWhiteSpace(email))
                        {
                            message.To.Add(email);
                        }
                    }

                    if (message.To.Count == 0)
                    {
                        _logger.LogError("No valid recipient email addresses provided.");
                        return false;
                    }

                    message.Subject = subject;
                    message.Body = body;
                    message.IsBodyHtml = isHtml;

                    if (attachmentPaths != null)
                    {
                        foreach (var path in attachmentPaths)
                        {
                            if (!string.IsNullOrWhiteSpace(path) && System.IO.File.Exists(path))
                            {
                                message.Attachments.Add(new Attachment(path));
                            }
                        }
                    }

                    using (var client = new SmtpClient(_smtpServer, _smtpPort))
                    {
                        client.EnableSsl = _enableSsl;
                        client.Credentials = new NetworkCredential(_smtpUsername, _smtpPassword);
                        client.Timeout = 30000;

                        await client.SendMailAsync(message);
                        _logger.LogInfo($"Email with attachments sent successfully to {string.Join(", ", toEmails)}");
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send email with attachments: {ex.Message}", ex);
                return false;
            }
        }

        public bool TestConnection()
        {
            if (string.IsNullOrEmpty(_smtpServer))
            {
                _logger.LogError("SMTP not configured. Cannot test connection.");
                return false;
            }

            try
            {
                using (var client = new SmtpClient(_smtpServer, _smtpPort))
                {
                    client.EnableSsl = _enableSsl;
                    client.Credentials = new NetworkCredential(_smtpUsername, _smtpPassword);
                    client.Timeout = 10000;

                    var testMessage = new MailMessage(_fromEmail, _fromEmail, "Test Connection", "This is a test message.");
                    client.Send(testMessage);
                    _logger.LogInfo("SMTP connection test successful.");
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"SMTP connection test failed: {ex.Message}", ex);
                return false;
            }
        }
    }
}
