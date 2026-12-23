namespace ShopSphere.Domain.Constants;

public static class RoleNames
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Admin = "Admin";
    public const string Customer = "Customer";
    public const string InventoryManager = "InventoryManager";
    public const string OrderManager = "OrderManager";
    public const string DeliveryManager = "DeliveryManager";

    public static readonly IReadOnlyCollection<string> All =
    [
        SuperAdmin,
        Admin,
        Customer,
        InventoryManager,
        OrderManager,
        DeliveryManager
    ];
}

