using System.Collections.Concurrent;
using backend.Application.Interfaces.Services;

namespace backend.Tests.Integration;

// Replaces the real SMTP sender in tests: emails are kept in memory, so a test can read the link
// the app sent, and no test ever needs a mail server.
public class FakeEmailSender : IEmailSender
{
    public record SentEmail(string To, string Subject, string HtmlBody);

    private readonly ConcurrentQueue<SentEmail> _sent = new();

    public IReadOnlyList<SentEmail> SentTo(string email) =>
        _sent.Where(e => e.To.Equals(email, StringComparison.OrdinalIgnoreCase)).ToList();

    public Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        _sent.Enqueue(new SentEmail(toEmail, subject, htmlBody));
        return Task.CompletedTask;
    }
}
