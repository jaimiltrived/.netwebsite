using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Web;

namespace main.site
{
    public static class EmailHelper
    {
        public static bool IsSmtpConfigured()
        {
            string user = ConfigurationManager.AppSettings["SmtpUser"] ?? "";
            string pass = ConfigurationManager.AppSettings["SmtpPass"] ?? "";
            return !string.IsNullOrWhiteSpace(user) && !string.IsNullOrWhiteSpace(pass);
        }

        public static bool SendEmail(string toEmail, string subject, string htmlBody, out string errorMsg)
        {
            errorMsg = string.Empty;
            string host = ConfigurationManager.AppSettings["SmtpHost"] ?? "smtp.gmail.com";
            int port = int.TryParse(ConfigurationManager.AppSettings["SmtpPort"], out int p) ? p : 587;
            bool enableSsl = !bool.TryParse(ConfigurationManager.AppSettings["SmtpEnableSsl"], out bool ssl) || ssl;
            string user = ConfigurationManager.AppSettings["SmtpUser"] ?? "";
            string pass = ConfigurationManager.AppSettings["SmtpPass"] ?? "";
            string from = ConfigurationManager.AppSettings["SmtpFrom"] ?? "noreply@svpms.local";
            string fromName = ConfigurationManager.AppSettings["SmtpFromName"] ?? "SVPMS Security Portal";

            // Always archive a local copy in App_Data/SentEmails for audit/testing
            try
            {
                if (HttpContext.Current != null)
                {
                    string dir = HttpContext.Current.Server.MapPath("~/App_Data/SentEmails");
                    if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                    string safeName = DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".html";
                    string filePath = Path.Combine(dir, safeName);
                    string logHeader = $"<!-- To: {toEmail} | Subject: {subject} | Date: {DateTime.Now} -->\n";
                    File.WriteAllText(filePath, logHeader + htmlBody);
                }
            }
            catch { }

            if (!IsSmtpConfigured())
            {
                errorMsg = "SMTP credentials not configured in Web.config; email archived locally for testing.";
                return false;
            }

            try
            {
                using (var msg = new MailMessage())
                {
                    msg.From = new MailAddress(string.IsNullOrWhiteSpace(from) ? user : from, fromName);
                    msg.To.Add(new MailAddress(toEmail));
                    msg.Subject = subject;
                    msg.Body = htmlBody;
                    msg.IsBodyHtml = true;

                    using (var client = new SmtpClient(host, port))
                    {
                        client.EnableSsl = enableSsl;
                        client.UseDefaultCredentials = false;
                        client.Credentials = new NetworkCredential(user, pass);
                        client.Timeout = 15000;
                        client.Send(msg);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return false;
            }
        }
    }
}
