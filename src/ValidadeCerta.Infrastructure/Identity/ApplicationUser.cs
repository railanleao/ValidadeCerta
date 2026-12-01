using Microsoft.AspNetCore.Identity;

namespace ValidadeCerta.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public ApplicationUser()
    {
        Id = Guid.NewGuid();
        SecurityStamp = Guid.NewGuid().ToString();
    }

    public string FullName { get; set; } = string.Empty;

    public string? AcceptedTermsVersion { get; set; }

    public DateTimeOffset? TermsAcceptedAt { get; set; }

    public void AcceptTerms(string version, DateTimeOffset acceptedAt)
    {
        AcceptedTermsVersion = version;
        TermsAcceptedAt = acceptedAt;
    }
}
