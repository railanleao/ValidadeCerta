using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Infrastructure.Identity;
using ValidadeCerta.Infrastructure.Persistence;

namespace ValidadeCerta.Web.Identity;

public sealed record NewAccount(string FullName, string Email, bool IsStoreOwner);

public sealed class AccountService(
    UserManager<ApplicationUser> userManager,
    AppDbContext db,
    TimeProvider timeProvider)
{
    public const string TermsVersion = "1.0";

    public Task<(IdentityResult Result, ApplicationUser User)> CreateWithPasswordAsync(NewAccount account, string password)
        => CreateAsync(account, emailConfirmed: false, user => userManager.CreateAsync(user, password));

    public Task<(IdentityResult Result, ApplicationUser User)> CreateWithExternalLoginAsync(NewAccount account, ExternalLoginInfo login)
        => CreateAsync(account, emailConfirmed: true, async user =>
        {
            var result = await userManager.CreateAsync(user);
            return result.Succeeded ? await userManager.AddLoginAsync(user, login) : result;
        });

    private async Task<(IdentityResult Result, ApplicationUser User)> CreateAsync(
        NewAccount account,
        bool emailConfirmed,
        Func<ApplicationUser, Task<IdentityResult>> createUser)
    {
        var email = account.Email.Trim();
        var strategy = db.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();

            var user = new ApplicationUser
            {
                FullName = account.FullName.Trim(),
                UserName = email,
                Email = email,
                EmailConfirmed = emailConfirmed,
            };
            user.AcceptTerms(TermsVersion, timeProvider.GetUtcNow());

            await using var transaction = await db.Database.BeginTransactionAsync();

            var result = await createUser(user);
            if (!result.Succeeded)
                return (result, user);

            string[] roles = account.IsStoreOwner ? [Roles.Consumer, Roles.StoreOwner] : [Roles.Consumer];
            result = await userManager.AddToRolesAsync(user, roles);
            if (!result.Succeeded)
                return (result, user);

            var consumer = new Consumer(user.Id, user.FullName, email);
            if (emailConfirmed)
                consumer.ConfirmEmail();

            db.Consumers.Add(consumer);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return (result, user);
        });
    }
}
