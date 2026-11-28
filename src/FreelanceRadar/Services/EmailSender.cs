namespace FreelanceRadar.Services;

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body);
}

public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body)
    {
        logger.LogInformation("EMAIL to {To} | {Subject} | {Body}", to, subject, body);
        return Task.CompletedTask;
    }
}
