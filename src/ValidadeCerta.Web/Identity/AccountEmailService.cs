using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ValidadeCerta.Application.Email;
using ValidadeCerta.Infrastructure.Identity;
using ValidadeCerta.Infrastructure.Persistence;
using ValidadeCerta.Web.Email;

namespace ValidadeCerta.Web.Identity;

public enum EmailSendResult
{
    Sent,
    Throttled,
    Failed,
}

public enum EmailConfirmationResult
{
    Confirmed,
    AlreadyConfirmed,
    Invalid,
}

public sealed class AccountEmailService(
    UserManager<ApplicationUser> userManager,
    AppDbContext db,
    IEmailService emailService,
    IMemoryCache cache,
    TimeProvider timeProvider,
    ILogger<AccountEmailService> logger)
{
    public const string ConfirmEmailRoute = "conta/confirmar-email";
    public const string ResetPasswordRoute = "conta/redefinir-senha";

    public static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(1);
    public const int DailyLimit = 5;

    public async Task<EmailSendResult> SendConfirmationAsync(ApplicationUser user, string baseUri)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (user.EmailConfirmed || string.IsNullOrWhiteSpace(user.Email))
            return EmailSendResult.Sent;

        if (!TryReserveSend("confirmation", user.Email))
            return EmailSendResult.Throttled;

        var token = Encode(await userManager.GenerateEmailConfirmationTokenAsync(user));
        var link = $"{baseUri.TrimEnd('/')}/{ConfirmEmailRoute}?userId={user.Id}&code={token}";

        return await SendAsync(EmailTemplates.EmailConfirmation(user.Email, user.FullName, link));
    }

    public async Task<EmailSendResult> ResendConfirmationAsync(string email, string baseUri)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        return user is null || user.EmailConfirmed
            ? EmailSendResult.Sent
            : await SendConfirmationAsync(user, baseUri);
    }

    public async Task<EmailSendResult> SendPasswordResetAsync(string email, string baseUri)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user?.Email is null)
            return EmailSendResult.Sent;

        if (!TryReserveSend("password-reset", user.Email))
            return EmailSendResult.Throttled;

        var token = Encode(await userManager.GeneratePasswordResetTokenAsync(user));
        var link = $"{baseUri.TrimEnd('/')}/{ResetPasswordRoute}?code={token}";

        return await SendAsync(EmailTemplates.PasswordReset(user.Email, user.FullName, link));
    }

    public async Task<EmailConfirmationResult> ConfirmEmailAsync(Guid userId, string? code)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return EmailConfirmationResult.Invalid;

        if (user.EmailConfirmed)
        {
            await SyncConsumerAsync(user.Id);
            return EmailConfirmationResult.AlreadyConfirmed;
        }

        if (Decode(code) is not { } token)
            return EmailConfirmationResult.Invalid;

        var result = await userManager.ConfirmEmailAsync(user, token);
        if (!result.Succeeded)
            return EmailConfirmationResult.Invalid;

        await SyncConsumerAsync(user.Id);
        return EmailConfirmationResult.Confirmed;
    }

    public async Task<IdentityResult> ResetPasswordAsync(string email, string? code, string newPassword)
    {
        var user = await userManager.FindByEmailAsync(email.Trim());
        if (user is null || Decode(code) is not { } token)
            return InvalidResetLink();

        var result = await userManager.ResetPasswordAsync(user, token, newPassword);
        if (!result.Succeeded)
        {
            return result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken))
                ? InvalidResetLink()
                : result;
        }

        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            await userManager.UpdateAsync(user);
            await SyncConsumerAsync(user.Id);
        }

        return result;
    }

    private async Task SyncConsumerAsync(Guid userId)
    {
        var consumer = await db.Consumers.FirstOrDefaultAsync(c => c.Id == userId);
        if (consumer is null || consumer.EmailConfirmed)
            return;

        consumer.ConfirmEmail();
        await db.SaveChangesAsync();
    }

    private async Task<EmailSendResult> SendAsync(EmailMessage message)
    {
        try
        {
            await emailService.SendAsync(message);
            return EmailSendResult.Sent;
        }
        catch (EmailDeliveryException ex)
        {
            logger.LogWarning(ex, "E-mail da conta não enviado.");
            return EmailSendResult.Failed;
        }
    }

    private bool TryReserveSend(string purpose, string email)
    {
        var key = $"account-email:{purpose}:{email.Trim().ToUpperInvariant()}";
        var now = timeProvider.GetUtcNow();
        var history = cache.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1);
            return new SendHistory();
        })!;

        lock (history)
        {
            history.Sent.RemoveAll(sentAt => now - sentAt >= TimeSpan.FromDays(1));
            if (history.Sent.Count >= DailyLimit || (history.Sent.Count > 0 && now - history.Sent[^1] < Cooldown))
                return false;

            history.Sent.Add(now);
            return true;
        }
    }

    private static string Encode(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    private static string? Decode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;

        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static IdentityResult InvalidResetLink()
        => IdentityResult.Failed(new IdentityError
        {
            Code = nameof(IdentityErrorDescriber.InvalidToken),
            Description = "O link para redefinir a senha é inválido ou expirou. Peça um novo.",
        });

    private sealed class SendHistory
    {
        public List<DateTimeOffset> Sent { get; } = [];
    }
}
