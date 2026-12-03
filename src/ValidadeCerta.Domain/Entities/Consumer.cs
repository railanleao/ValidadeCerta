using ValidadeCerta.Domain.Common;

namespace ValidadeCerta.Domain.Entities;

public class Consumer : Entity
{
    public const int NoShowLimit = 3;

    public static readonly TimeSpan NoShowWindow = TimeSpan.FromDays(30);
    public static readonly TimeSpan NoShowSuspension = TimeSpan.FromDays(7);

    private Consumer()
    {
        Name = string.Empty;
        Email = string.Empty;
    }

    public Consumer(string name, string email)
        : this()
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome é obrigatório.");
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new DomainException("Informe um e-mail válido.");

        Name = name.Trim();
        Email = email.Trim().ToLowerInvariant();
    }

    public Consumer(Guid userId, string name, string email)
        : this(name, email)
    {
        if (userId == Guid.Empty)
            throw new DomainException("O usuário do consumidor é obrigatório.");

        Id = userId;
    }

    public string Name { get; private set; }

    public string Email { get; private set; }

    public bool EmailConfirmed { get; private set; }

    public DateTimeOffset? SuspendedUntil { get; private set; }

    public string FirstName => Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];

    public void ConfirmEmail() => EmailConfirmed = true;

    public bool IsSuspended(DateTimeOffset now) => SuspendedUntil is { } until && until > now;

    public bool CanReserve(DateTimeOffset now) => EmailConfirmed && !IsSuspended(now);

    public void Suspend(DateTimeOffset until) => SuspendedUntil = until;

    public void LiftSuspension() => SuspendedUntil = null;

    public bool ApplyNoShowPolicy(int noShowsInWindow, DateTimeOffset now)
    {
        if (noShowsInWindow < NoShowLimit || IsSuspended(now))
            return false;

        SuspendedUntil = now + NoShowSuspension;
        return true;
    }
}
