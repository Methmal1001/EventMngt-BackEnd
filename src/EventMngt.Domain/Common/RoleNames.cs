namespace EventMngt.Domain.Common;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
    public const string Vendor = "Vendor";
    public static readonly string[] All = [Admin, Customer, Vendor];
}
