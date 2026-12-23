using FluentAssertions;
using ShopSphere.Application.Common.Models;
using ShopSphere.Domain.Constants;
using Xunit;

namespace ShopSphere.UnitTests.Domain;

public class FoundationSmokeTests
{
    [Fact]
    public void RoleNames_ShouldContainAllRequiredEnterpriseRoles()
    {
        RoleNames.All.Should().BeEquivalentTo([
            "SuperAdmin",
            "Admin",
            "Customer",
            "InventoryManager",
            "OrderManager",
            "DeliveryManager"
        ]);
    }

    [Fact]
    public void PaginationQuery_ShouldClampPageSize()
    {
        var query = new PaginationQuery { PageSize = 500 };
        query.PageSize.Should().Be(100);

        query.PageSize = 0;
        query.PageSize.Should().Be(20);
    }
}

