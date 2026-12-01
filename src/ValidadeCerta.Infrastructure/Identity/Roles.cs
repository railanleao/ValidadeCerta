namespace ValidadeCerta.Infrastructure.Identity;

public static class Roles
{
    public const string Consumer = "Consumer";
    public const string StoreOwner = "StoreOwner";
    public const string Admin = "Admin";

    public static readonly IReadOnlyList<string> All = [Consumer, StoreOwner, Admin];
}
