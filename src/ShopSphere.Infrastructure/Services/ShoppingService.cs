using Microsoft.EntityFrameworkCore;
using ShopSphere.Application.Common.Exceptions;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Application.Features.Shopping;
using ShopSphere.Domain.Entities.Customers;
using ShopSphere.Domain.Entities.Shopping;
using ShopSphere.Infrastructure.Persistence;

namespace ShopSphere.Infrastructure.Services;

public sealed class ShoppingService(
    ShopSphereDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IShoppingService
{
    public async Task<CartDto> GetCartAsync(Guid userId, CancellationToken ct = default)
    {
        var cart = await dbContext.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Images)
            .Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Discount)
            .Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p => p.InventoryItems)
            .Include(c => c.Items).ThenInclude(i => i.ProductVariant)
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);

        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            dbContext.Carts.Add(cart);
            await dbContext.SaveChangesAsync(ct);
        }

        return MapCart(cart, dateTimeProvider.UtcNow);
    }

    public async Task<CartDto> AddCartItemAsync(Guid userId, AddCartItemRequest request, CancellationToken ct = default)
    {
        var product = await dbContext.Products
            .Include(p => p.Discount)
            .Include(p => p.Variants)
            .Include(p => p.InventoryItems)
            .FirstOrDefaultAsync(p => p.Id == request.ProductId && p.IsActive, ct)
            ?? throw new NotFoundException("Product", request.ProductId);

        decimal priceAdjustment = 0;
        if (request.ProductVariantId.HasValue)
        {
            var variant = product.Variants.FirstOrDefault(v => v.Id == request.ProductVariantId.Value && v.IsActive)
                ?? throw new NotFoundException("ProductVariant", request.ProductVariantId.Value);
            priceAdjustment = variant.PriceAdjustment;
        }

        var availableStock = product.InventoryItems
            .Where(i => i.ProductVariantId == request.ProductVariantId)
            .Sum(i => Math.Max(0, i.QuantityOnHand - i.QuantityReserved));

        if (availableStock == 0)
            throw new BadRequestException("This product is currently out of stock.");

        var cart = await dbContext.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == userId, ct);
        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            dbContext.Carts.Add(cart);
        }

        var unitPrice = CatalogService.CalculateEffectivePrice(product, dateTimeProvider.UtcNow) + priceAdjustment;
        var existing = cart.Items.FirstOrDefault(i => i.ProductId == request.ProductId && i.ProductVariantId == request.ProductVariantId);

        var newQty = (existing?.Quantity ?? 0) + request.Quantity;
        if (newQty > availableStock)
            throw new BadRequestException($"Only {availableStock} units are currently available in stock.");

        if (existing is not null)
        {
            existing.Quantity = newQty;
            existing.UnitPriceSnapshot = unitPrice;
        }
        else
        {
            var newItem = new CartItem
            {
                CartId = cart.Id,
                ProductId = request.ProductId,
                ProductVariantId = request.ProductVariantId,
                Quantity = request.Quantity,
                UnitPriceSnapshot = unitPrice
            };
            dbContext.CartItems.Add(newItem);
        }

        await dbContext.SaveChangesAsync(ct);
        return await GetCartAsync(userId, ct);
    }

    public async Task<CartDto> UpdateCartItemAsync(Guid userId, Guid itemId, UpdateCartItemRequest request, CancellationToken ct = default)
    {
        var item = await dbContext.CartItems
            .Include(i => i.Cart)
            .Include(i => i.Product).ThenInclude(p => p.InventoryItems)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Cart.UserId == userId, ct)
            ?? throw new NotFoundException("CartItem", itemId);

        if (request.Quantity <= 0)
        {
            dbContext.CartItems.Remove(item);
        }
        else
        {
            var available = item.Product.InventoryItems
                .Where(inv => inv.ProductVariantId == item.ProductVariantId)
                .Sum(inv => Math.Max(0, inv.QuantityOnHand - inv.QuantityReserved));
            if (request.Quantity > available)
                throw new BadRequestException($"Only {available} units are available in stock.");

            item.Quantity = request.Quantity;
        }

        await dbContext.SaveChangesAsync(ct);
        return await GetCartAsync(userId, ct);
    }

    public async Task<CartDto> RemoveCartItemAsync(Guid userId, Guid itemId, CancellationToken ct = default)
    {
        var item = await dbContext.CartItems.Include(i => i.Cart)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Cart.UserId == userId, ct)
            ?? throw new NotFoundException("CartItem", itemId);

        dbContext.CartItems.Remove(item);
        await dbContext.SaveChangesAsync(ct);
        return await GetCartAsync(userId, ct);
    }

    public async Task ClearCartAsync(Guid userId, CancellationToken ct = default)
    {
        var cart = await dbContext.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == userId, ct);
        if (cart is not null && cart.Items.Count > 0)
        {
            dbContext.CartItems.RemoveRange(cart.Items);
            await dbContext.SaveChangesAsync(ct);
        }
    }

    public async Task<WishlistDto> GetWishlistAsync(Guid userId, CancellationToken ct = default)
    {
        var wishlist = await dbContext.Wishlists
            .Include(w => w.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Images)
            .Include(w => w.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Discount)
            .Include(w => w.Items).ThenInclude(i => i.Product).ThenInclude(p => p.InventoryItems)
            .Include(w => w.Items).ThenInclude(i => i.ProductVariant)
            .FirstOrDefaultAsync(w => w.UserId == userId, ct);

        if (wishlist is null)
        {
            wishlist = new Wishlist { UserId = userId };
            dbContext.Wishlists.Add(wishlist);
            await dbContext.SaveChangesAsync(ct);
        }

        var now = dateTimeProvider.UtcNow;
        return new WishlistDto(wishlist.Id, wishlist.Items.OrderByDescending(i => i.AddedAt).Select(i => new WishlistItemDto(
            i.Id,
            i.ProductId,
            i.Product.Name,
            i.Product.Slug,
            i.ProductVariantId,
            i.ProductVariant?.Name,
            i.Product.Images.OrderByDescending(img => img.IsPrimary).FirstOrDefault()?.ImageUrl,
            CatalogService.CalculateEffectivePrice(i.Product, now) + (i.ProductVariant?.PriceAdjustment ?? 0),
            i.Product.CompareAtPrice,
            i.Product.InventoryItems.Any(inv => inv.QuantityOnHand > inv.QuantityReserved),
            i.AddedAt)).ToList());
    }

    public async Task<WishlistDto> AddWishlistItemAsync(Guid userId, AddWishlistItemRequest request, CancellationToken ct = default)
    {
        if (!await dbContext.Products.AnyAsync(p => p.Id == request.ProductId, ct))
            throw new NotFoundException("Product", request.ProductId);

        var wishlist = await dbContext.Wishlists.Include(w => w.Items).FirstOrDefaultAsync(w => w.UserId == userId, ct);
        if (wishlist is null)
        {
            wishlist = new Wishlist { UserId = userId };
            dbContext.Wishlists.Add(wishlist);
        }

        if (!wishlist.Items.Any(i => i.ProductId == request.ProductId && i.ProductVariantId == request.ProductVariantId))
        {
            dbContext.WishlistItems.Add(new WishlistItem
            {
                WishlistId = wishlist.Id,
                ProductId = request.ProductId,
                ProductVariantId = request.ProductVariantId
            });
            await dbContext.SaveChangesAsync(ct);
        }

        return await GetWishlistAsync(userId, ct);
    }

    public async Task<WishlistDto> RemoveWishlistItemAsync(Guid userId, Guid itemId, CancellationToken ct = default)
    {
        var item = await dbContext.WishlistItems.Include(i => i.Wishlist)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Wishlist.UserId == userId, ct)
            ?? throw new NotFoundException("WishlistItem", itemId);

        dbContext.WishlistItems.Remove(item);
        await dbContext.SaveChangesAsync(ct);
        return await GetWishlistAsync(userId, ct);
    }

    public async Task<CustomerProfileDto> GetProfileAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await dbContext.Users.AsNoTracking().Include(u => u.CustomerProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("User", userId);

        var p = user.CustomerProfile;
        return new CustomerProfileDto(user.Id, user.Email, user.FirstName, user.LastName, user.PhoneNumber,
            p?.DateOfBirth, p?.Gender ?? Domain.Enums.Gender.Unspecified, p?.AvatarUrl,
            p?.PreferredLanguage ?? "en", p?.PreferredCurrency ?? "INR", p?.MarketingOptIn ?? false, p?.LoyaltyPoints ?? 0);
    }

    public async Task<CustomerProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken ct = default)
    {
        var user = await dbContext.Users.Include(u => u.CustomerProfile)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("User", userId);

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = request.PhoneNumber?.Trim();

        user.CustomerProfile ??= new CustomerProfile { UserId = userId };
        user.CustomerProfile.DateOfBirth = request.DateOfBirth;
        user.CustomerProfile.Gender = request.Gender;
        user.CustomerProfile.PreferredLanguage = request.PreferredLanguage;
        user.CustomerProfile.PreferredCurrency = request.PreferredCurrency;
        user.CustomerProfile.MarketingOptIn = request.MarketingOptIn;

        await dbContext.SaveChangesAsync(ct);
        return await GetProfileAsync(userId, ct);
    }

    public async Task<IReadOnlyList<AddressDto>> GetAddressesAsync(Guid userId, CancellationToken ct = default)
        => await dbContext.Addresses.AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefaultShipping).ThenByDescending(a => a.CreatedAt)
            .Select(a => new AddressDto(a.Id, a.Label, a.FullName, a.PhoneNumber, a.AddressLine1, a.AddressLine2, a.Landmark, a.City, a.State, a.PostalCode, a.Country, a.AddressType, a.IsDefaultShipping, a.IsDefaultBilling))
            .ToListAsync(ct);

    public async Task<AddressDto> CreateAddressAsync(Guid userId, UpsertAddressRequest request, CancellationToken ct = default)
    {
        if (request.IsDefaultShipping) await ClearDefaultFlagsAsync(userId, shipping: true, billing: false, ct);
        if (request.IsDefaultBilling) await ClearDefaultFlagsAsync(userId, shipping: false, billing: true, ct);

        var address = new Address
        {
            UserId = userId,
            Label = request.Label.Trim(),
            FullName = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            AddressLine1 = request.AddressLine1.Trim(),
            AddressLine2 = request.AddressLine2?.Trim(),
            Landmark = request.Landmark?.Trim(),
            City = request.City.Trim(),
            State = request.State.Trim(),
            PostalCode = request.PostalCode.Trim(),
            Country = request.Country.Trim(),
            AddressType = request.AddressType,
            IsDefaultShipping = request.IsDefaultShipping,
            IsDefaultBilling = request.IsDefaultBilling
        };

        dbContext.Addresses.Add(address);
        await dbContext.SaveChangesAsync(ct);
        return new AddressDto(address.Id, address.Label, address.FullName, address.PhoneNumber, address.AddressLine1, address.AddressLine2, address.Landmark, address.City, address.State, address.PostalCode, address.Country, address.AddressType, address.IsDefaultShipping, address.IsDefaultBilling);
    }

    public async Task<AddressDto> UpdateAddressAsync(Guid userId, Guid addressId, UpsertAddressRequest request, CancellationToken ct = default)
    {
        var address = await dbContext.Addresses.FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId, ct)
            ?? throw new NotFoundException("Address", addressId);

        if (request.IsDefaultShipping) await ClearDefaultFlagsAsync(userId, shipping: true, billing: false, ct);
        if (request.IsDefaultBilling) await ClearDefaultFlagsAsync(userId, shipping: false, billing: true, ct);

        address.Label = request.Label.Trim();
        address.FullName = request.FullName.Trim();
        address.PhoneNumber = request.PhoneNumber.Trim();
        address.AddressLine1 = request.AddressLine1.Trim();
        address.AddressLine2 = request.AddressLine2?.Trim();
        address.Landmark = request.Landmark?.Trim();
        address.City = request.City.Trim();
        address.State = request.State.Trim();
        address.PostalCode = request.PostalCode.Trim();
        address.Country = request.Country.Trim();
        address.AddressType = request.AddressType;
        address.IsDefaultShipping = request.IsDefaultShipping;
        address.IsDefaultBilling = request.IsDefaultBilling;

        await dbContext.SaveChangesAsync(ct);
        return new AddressDto(address.Id, address.Label, address.FullName, address.PhoneNumber, address.AddressLine1, address.AddressLine2, address.Landmark, address.City, address.State, address.PostalCode, address.Country, address.AddressType, address.IsDefaultShipping, address.IsDefaultBilling);
    }

    public async Task DeleteAddressAsync(Guid userId, Guid addressId, CancellationToken ct = default)
    {
        var address = await dbContext.Addresses.FirstOrDefaultAsync(a => a.Id == addressId && a.UserId == userId, ct)
            ?? throw new NotFoundException("Address", addressId);
        dbContext.Addresses.Remove(address);
        await dbContext.SaveChangesAsync(ct);
    }

    private async Task ClearDefaultFlagsAsync(Guid userId, bool shipping, bool billing, CancellationToken ct)
    {
        var addresses = await dbContext.Addresses.Where(a => a.UserId == userId).ToListAsync(ct);
        foreach (var a in addresses)
        {
            if (shipping) a.IsDefaultShipping = false;
            if (billing) a.IsDefaultBilling = false;
        }
    }

    private static CartDto MapCart(Cart cart, DateTimeOffset now)
    {
        var items = cart.Items.Select(i =>
        {
            var unitPrice = CatalogService.CalculateEffectivePrice(i.Product, now) + (i.ProductVariant?.PriceAdjustment ?? 0);
            var available = i.Product.InventoryItems
                .Where(inv => inv.ProductVariantId == i.ProductVariantId)
                .Sum(inv => Math.Max(0, inv.QuantityOnHand - inv.QuantityReserved));
            return new CartItemDto(
                i.Id,
                i.ProductId,
                i.Product.Name,
                i.Product.Slug,
                i.ProductVariant?.Sku ?? i.Product.Sku,
                i.ProductVariantId,
                i.ProductVariant?.Name,
                i.Product.Images.OrderByDescending(img => img.IsPrimary).FirstOrDefault()?.ImageUrl,
                i.Quantity,
                unitPrice,
                unitPrice * i.Quantity,
                i.Product.TaxRatePercent,
                available);
        }).ToList();

        var subTotal = items.Sum(x => x.LineSubTotal);
        var estimatedTax = Math.Round(items.Sum(x => x.LineSubTotal * (x.TaxRatePercent / 100m)), 2);
        var shipping = subTotal == 0 || subTotal >= 999 ? 0m : 79m;

        return new CartDto(cart.Id, items, items.Sum(x => x.Quantity), subTotal, estimatedTax, shipping, subTotal + estimatedTax + shipping);
    }
}

