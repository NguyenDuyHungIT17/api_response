using IdentityServer.Application.Interfaces;

namespace IdentityServer.Infrastructure.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailConfirmationAsync(string email, string token)
        {
            var confirmUrl = $"{_configuration["App:BaseUrl"]}/confirm-email?email={email}&token={Uri.EscapeDataString(token)}";
            var subject = "Confirm Your Email";
            var body = $"Please confirm your email by clicking: {confirmUrl}";

            await SendEmailAsync(email, subject, body);
        }

        public async Task SendPasswordResetAsync(string email, string token)
        {
            var resetUrl = $"{_configuration["App:BaseUrl"]}/reset-password?email={email}&token={Uri.EscapeDataString(token)}";
            var subject = "Reset Your Password";
            var body = $"Reset your password by clicking: {resetUrl}";

            await SendEmailAsync(email, subject, body);
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            // TODO: Implement real email service (SendGrid, SMTP, etc.)
            _logger.LogInformation("EMAIL: To={To}, Subject={Subject}", to, subject);
            await Task.CompletedTask;
        }
    }
}
