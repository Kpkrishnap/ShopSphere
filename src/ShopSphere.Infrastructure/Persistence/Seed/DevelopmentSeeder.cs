using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShopSphere.Domain.Constants;
using ShopSphere.Domain.Entities.Catalog;
using ShopSphere.Domain.Entities.Customers;
using ShopSphere.Domain.Entities.Identity;
using ShopSphere.Domain.Entities.Inventory;
using ShopSphere.Domain.Entities.Orders;
using ShopSphere.Domain.Entities.Payments;
using ShopSphere.Domain.Entities.Promotions;
using ShopSphere.Domain.Entities.Shipping;
using ShopSphere.Domain.Enums;

namespace ShopSphere.Infrastructure.Persistence.Seed;

public sealed class DevelopmentSeeder(
    ShopSphereDbContext dbContext,
    ILogger<DevelopmentSeeder> logger)
{
    private readonly PasswordHasher<User> _passwordHasher = new();

    public async Task SeedAsync(bool seedSampleData, CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync(cancellationToken);

        if (!seedSampleData)
        {
            return;
        }

        if (await dbContext.Products.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Development seed data already present. Skipping.");
            return;
        }

        logger.LogInformation("Seeding ShopSphere development data...");

        var users = await SeedUsersAsync(cancellationToken);
        var categories = await SeedCategoriesAsync(cancellationToken);
        var brands = await SeedBrandsAsync(cancellationToken);
        var discounts = await SeedDiscountsAsync(cancellationToken);
        var coupons = await SeedCouponsAsync(cancellationToken);
        var warehouses = await SeedWarehousesAsync(cancellationToken);
        var products = await SeedProductsAsync(categories, brands, discounts, cancellationToken);
        await SeedInventoryAsync(warehouses, products, cancellationToken);
        await SeedAddressesOrdersAndReviewsAsync(users, products, warehouses, coupons, cancellationToken);

        logger.LogInformation("ShopSphere development seed completed with {ProductCount} products.", products.Count);
    }

    private async Task SeedRolesAsync(CancellationToken ct)
    {
        var existing = await dbContext.Roles.Select(r => r.NormalizedName).ToListAsync(ct);
        var descriptions = new Dictionary<string, string>
        {
            [RoleNames.SuperAdmin] = "Full platform administration and security control",
            [RoleNames.Admin] = "Catalog, customer, order, promotion, and analytics management",
            [RoleNames.Customer] = "Standard storefront customer",
            [RoleNames.InventoryManager] = "Warehouse stock, allocation, and low-stock operations",
            [RoleNames.OrderManager] = "Order fulfillment, cancellations, and return processing",
            [RoleNames.DeliveryManager] = "Shipment dispatch and delivery tracking operations"
        };

        var added = false;
        foreach (var roleName in RoleNames.All)
        {
            var normalized = roleName.ToUpperInvariant();
            if (existing.Contains(normalized))
            {
                continue;
            }

            dbContext.Roles.Add(new Role
            {
                Name = roleName,
                NormalizedName = normalized,
                Description = descriptions.GetValueOrDefault(roleName),
                IsSystemRole = true
            });
            added = true;
        }

        if (added)
        {
            await dbContext.SaveChangesAsync(ct);
        }
    }

    private async Task<List<User>> SeedUsersAsync(CancellationToken ct)
    {
        var roles = await dbContext.Roles.ToDictionaryAsync(r => r.Name, ct);
        var created = new List<User>();

        User CreateUser(string email, string password, string firstName, string lastName, string phone, params string[] roleNames)
        {
            var user = new User
            {
                Email = email,
                NormalizedEmail = email.ToUpperInvariant(),
                FirstName = firstName,
                LastName = lastName,
                PhoneNumber = phone,
                EmailConfirmed = true,
                IsActive = true
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, password);
            foreach (var roleName in roleNames)
            {
                user.UserRoles.Add(new UserRole { User = user, RoleId = roles[roleName].Id });
            }

            user.CustomerProfile = new CustomerProfile
            {
                User = user,
                PreferredLanguage = "en",
                PreferredCurrency = "INR",
                LoyaltyPoints = roleNames.Contains(RoleNames.Customer) ? 250 : 0
            };

            return user;
        }

        // Documented DEVELOPMENT-ONLY credentials. Never seed in Production.
        created.Add(CreateUser("superadmin@shopsphere.local", "SuperAdmin@123!", "Aarav", "Mehta", "+91-9800000001", RoleNames.SuperAdmin, RoleNames.Admin));
        created.Add(CreateUser("admin@shopsphere.local", "Admin@123!", "Kavya", "Nair", "+91-9800000002", RoleNames.Admin));
        created.Add(CreateUser("manager@shopsphere.local", "Manager@123!", "Rohan", "Kulkarni", "+91-9800000003", RoleNames.InventoryManager, RoleNames.OrderManager, RoleNames.DeliveryManager));
        created.Add(CreateUser("priya.sharma@example.com", "Customer@123!", "Priya", "Sharma", "+91-9811111111", RoleNames.Customer));
        created.Add(CreateUser("rahul.verma@example.com", "Customer@123!", "Rahul", "Verma", "+91-9822222222", RoleNames.Customer));
        created.Add(CreateUser("ananya.patel@example.com", "Customer@123!", "Ananya", "Patel", "+91-9833333333", RoleNames.Customer));

        dbContext.Users.AddRange(created);
        await dbContext.SaveChangesAsync(ct);
        return created;
    }

    private async Task<List<Category>> SeedCategoriesAsync(CancellationToken ct)
    {
        var roots = new List<Category>
        {
            new() { Name = "Electronics", Slug = "electronics", Description = "Smartphones, laptops, audio, and gadgets", DisplayOrder = 1, ImageUrl = "https://placehold.co/600x400/1e293b/f8fafc?text=Electronics" },
            new() { Name = "Fashion", Slug = "fashion", Description = "Apparel, footwear, and everyday essentials", DisplayOrder = 2, ImageUrl = "https://placehold.co/600x400/334155/f8fafc?text=Fashion" },
            new() { Name = "Home & Kitchen", Slug = "home-kitchen", Description = "Appliances, cookware, and smart home living", DisplayOrder = 3, ImageUrl = "https://placehold.co/600x400/0f766e/f8fafc?text=Home+%26+Kitchen" },
            new() { Name = "Sports & Fitness", Slug = "sports-fitness", Description = "Gear, wearables, and active lifestyle", DisplayOrder = 4, ImageUrl = "https://placehold.co/600x400/1d4ed8/f8fafc?text=Sports" },
            new() { Name = "Beauty & Care", Slug = "beauty-care", Description = "Skincare, grooming, and personal care", DisplayOrder = 5, ImageUrl = "https://placehold.co/600x400/9d174d/f8fafc?text=Beauty" },
            new() { Name = "Books", Slug = "books", Description = "Software engineering, business, and fiction", DisplayOrder = 6, ImageUrl = "https://placehold.co/600x400/7c2d12/f8fafc?text=Books" },
            new() { Name = "Accessories", Slug = "accessories", Description = "Bags, watches, chargers, and desk gear", DisplayOrder = 7, ImageUrl = "https://placehold.co/600x400/4338ca/f8fafc?text=Accessories" },
            new() { Name = "Gaming", Slug = "gaming", Description = "Consoles, peripherals, and PC components", DisplayOrder = 8, ImageUrl = "https://placehold.co/600x400/0f172a/38bdf8?text=Gaming" }
        };

        dbContext.Categories.AddRange(roots);
        await dbContext.SaveChangesAsync(ct);

        var subs = new List<Category>
        {
            new() { Name = "Smartphones", Slug = "smartphones", ParentCategoryId = roots[0].Id, DisplayOrder = 1 },
            new() { Name = "Laptops", Slug = "laptops", ParentCategoryId = roots[0].Id, DisplayOrder = 2 },
            new() { Name = "Audio", Slug = "audio", ParentCategoryId = roots[0].Id, DisplayOrder = 3 },
            new() { Name = "Men's Wear", Slug = "mens-wear", ParentCategoryId = roots[1].Id, DisplayOrder = 1 },
            new() { Name = "Women's Wear", Slug = "womens-wear", ParentCategoryId = roots[1].Id, DisplayOrder = 2 },
            new() { Name = "Kitchen Appliances", Slug = "kitchen-appliances", ParentCategoryId = roots[2].Id, DisplayOrder = 1 }
        };

        dbContext.Categories.AddRange(subs);
        await dbContext.SaveChangesAsync(ct);

        return [.. roots, .. subs];
    }

    private async Task<List<Brand>> SeedBrandsAsync(CancellationToken ct)
    {
        string[] brandNames =
        [
            "AstraTech", "NordSound", "Velocity", "UrbanLoom", "Solstice", "AeroFit",
            "Brevity Home", "PulseGear", "VertexBooks", "Luminary", "CoreTech", "Zenith"
        ];

        var brands = brandNames.Select(name => new Brand
        {
            Name = name,
            Slug = name.ToLowerInvariant().Replace(" ", "-"),
            Description = $"Official {name} store on ShopSphere",
            LogoUrl = $"https://placehold.co/240x100/f1f5f9/0f172a?text={Uri.EscapeDataString(name)}",
            IsActive = true
        }).ToList();

        dbContext.Brands.AddRange(brands);
        await dbContext.SaveChangesAsync(ct);
        return brands;
    }

    private async Task<List<Discount>> SeedDiscountsAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var discounts = new List<Discount>
        {
            new() { Name = "Launch Tech Deal", Description = "10% off selected electronics", DiscountType = DiscountType.Percentage, DiscountValue = 10, StartDate = now.AddDays(-7), EndDate = now.AddDays(90), IsActive = true },
            new() { Name = "Seasonal Style Offer", Description = "15% off fashion essentials", DiscountType = DiscountType.Percentage, DiscountValue = 15, StartDate = now.AddDays(-7), EndDate = now.AddDays(60), IsActive = true },
            new() { Name = "Home Upgrade Flat Off", Description = "₹500 off home & kitchen picks", DiscountType = DiscountType.FixedAmount, DiscountValue = 500, StartDate = now.AddDays(-3), EndDate = now.AddDays(45), IsActive = true }
        };

        dbContext.Discounts.AddRange(discounts);
        await dbContext.SaveChangesAsync(ct);
        return discounts;
    }

    private async Task<List<Coupon>> SeedCouponsAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var coupons = new List<Coupon>
        {
            new() { Code = "WELCOME10", Description = "10% off your first order (max ₹1,500)", DiscountType = DiscountType.Percentage, DiscountValue = 10, MinimumOrderAmount = 999, MaximumDiscountAmount = 1500, MaxUsageTotal = 1000, MaxUsagePerUser = 1, ValidFrom = now.AddDays(-10), ValidTo = now.AddDays(180), IsActive = true },
            new() { Code = "SAVE500", Description = "Flat ₹500 off orders above ₹3,999", DiscountType = DiscountType.FixedAmount, DiscountValue = 500, MinimumOrderAmount = 3999, MaxUsageTotal = 500, MaxUsagePerUser = 2, ValidFrom = now.AddDays(-10), ValidTo = now.AddDays(120), IsActive = true },
            new() { Code = "FESTIVE15", Description = "15% festive discount (max ₹2,500)", DiscountType = DiscountType.Percentage, DiscountValue = 15, MinimumOrderAmount = 2499, MaximumDiscountAmount = 2500, MaxUsageTotal = 300, MaxUsagePerUser = 1, ValidFrom = now.AddDays(-5), ValidTo = now.AddDays(60), IsActive = true },
            new() { Code = "TECH250", Description = "Flat ₹250 off on orders above ₹1,999", DiscountType = DiscountType.FixedAmount, DiscountValue = 250, MinimumOrderAmount = 1999, MaxUsageTotal = 500, MaxUsagePerUser = 3, ValidFrom = now.AddDays(-10), ValidTo = now.AddDays(90), IsActive = true }
        };

        dbContext.Coupons.AddRange(coupons);
        await dbContext.SaveChangesAsync(ct);
        return coupons;
    }

    private async Task<List<Warehouse>> SeedWarehousesAsync(CancellationToken ct)
    {
        var warehouses = new List<Warehouse>
        {
            new() { Code = "WH-MUM-01", Name = "Mumbai West Fulfillment Hub", AddressLine1 = "Plot 14, Bhiwandi Logistics Park", City = "Mumbai", State = "Maharashtra", PostalCode = "421302", Country = "India", ContactEmail = "mumbai-hub@shopsphere.local", ContactPhone = "+91-22-40001001" },
            new() { Code = "WH-BLR-01", Name = "Bengaluru South Tech Depot", AddressLine1 = "No. 88, Hosur Road Industrial Zone", City = "Bengaluru", State = "Karnataka", PostalCode = "560100", Country = "India", ContactEmail = "blr-hub@shopsphere.local", ContactPhone = "+91-80-40002002" },
            new() { Code = "WH-DEL-01", Name = "Delhi NCR North Center", AddressLine1 = "Sector 32, Gurugram Logistics Corridor", City = "Gurugram", State = "Haryana", PostalCode = "122001", Country = "India", ContactEmail = "ncr-hub@shopsphere.local", ContactPhone = "+91-124-40003003" }
        };

        dbContext.Warehouses.AddRange(warehouses);
        await dbContext.SaveChangesAsync(ct);
        return warehouses;
    }

    private async Task<List<Product>> SeedProductsAsync(
        List<Category> categories,
        List<Brand> brands,
        List<Discount> discounts,
        CancellationToken ct)
    {
        var cat = categories.ToDictionary(c => c.Slug);
        var rng = new Random(42);

        (string Name, string CatSlug, int BrandIdx, decimal Price, decimal CompareAt, bool Featured, string ShortDesc)[] catalog =
        [
            // Electronics - Smartphones & Laptops & Audio (18)
            ("AstraPhone 15 Pro 256GB", "smartphones", 0, 79999, 89999, true, "6.3-inch LTPO OLED, triple pro camera, titanium frame"),
            ("AstraPhone 15 Air 128GB", "smartphones", 0, 54999, 59999, true, "Featherweight flagship with all-day battery"),
            ("CoreTech Nova 5G 256GB", "smartphones", 10, 29999, 34999, false, "120Hz AMOLED, 67W fast charging, 50MP OIS"),
            ("CoreTech Pulse Mini 128GB", "smartphones", 10, 18999, 21999, false, "Compact 5G smartphone with clean OS"),
            ("AstraBook Ultra 14 M3", "laptops", 0, 114999, 129999, true, "14-inch 2.8K OLED, 16GB RAM, 1TB NVMe SSD"),
            ("CoreTech Studio 16 Creator", "laptops", 10, 89999, 99999, true, "RTX graphics, color-accurate display, aluminum chassis"),
            ("Zenith Feather 13 Ultrabook", "laptops", 11, 68999, 76999, false, "1.08kg business ultrabook with 18-hour battery"),
            ("Velocity Edge 15 Gaming", "laptops", 2, 94999, 108999, true, "165Hz QHD, mechanical keyboard, dual vapor cooling"),
            ("NordSound QuietPro ANC", "audio", 1, 22999, 27999, true, "Adaptive noise cancellation, 40-hour playtime"),
            ("NordSound AirBuds Studio", "audio", 1, 8999, 11999, false, "Lossless wireless earbuds with spatial audio"),
            ("PulseGear Boom Mini Speaker", "audio", 7, 4499, 5999, false, "IP67 waterproof portable Bluetooth speaker"),
            ("NordSound Soundbar 5.1", "audio", 1, 28999, 34999, false, "Dolby Atmos cinema bar with wireless subwoofer"),
            ("Luminary 4K Smart Monitor 27", "electronics", 9, 32999, 39999, true, "IPS HDR400, USB-C 90W power delivery"),
            ("CoreTech Tab Pro 11", "electronics", 10, 39999, 44999, false, "120Hz tablet with magnetic stylus support"),
            ("AstraWatch Series 7 GPS", "electronics", 0, 24999, 28999, true, "Titanium case, ECG, dual-frequency GPS"),
            ("CoreTech GaN Charger 100W", "accessories", 10, 3499, 4499, false, "3-port compact USB-C power adapter"),
            ("AstraPower MagSafe 10000mAh", "accessories", 0, 2999, 3799, false, "Magnetic wireless power bank with stand"),
            ("Zenith Mesh Wi-Fi 6E Kit", "electronics", 11, 14999, 18999, false, "Tri-band whole-home router system (2-pack)"),

            // Fashion (10)
            ("UrbanLoom Supima Cotton Tee", "mens-wear", 3, 999, 1499, false, "Breathable 220GSM combed cotton crewneck"),
            ("UrbanLoom Tailored Chino Pants", "mens-wear", 3, 2199, 2999, false, "Stretch twill everyday slim-fit trousers"),
            ("UrbanLoom Linen Overshirt", "mens-wear", 3, 2699, 3499, true, "Relaxed resort weave with matte buttons"),
            ("UrbanLoom Merino Pullover", "mens-wear", 3, 3999, 4999, false, "Lightweight fine-knit sweater"),
            ("Solstice Pleated Midi Dress", "womens-wear", 4, 3299, 4299, true, "Flowy breathable silhouette for day to evening"),
            ("Solstice Structured Blazer", "womens-wear", 4, 4999, 6499, false, "Tailored single-breasted modern blazer"),
            ("Solstice Organic Denim Jacket", "womens-wear", 4, 3599, 4599, false, "Classic medium wash with recycled hardware"),
            ("AeroFit CloudRun Sneakers", "fashion", 5, 5999, 7499, true, "Responsive foam midsole, engineered knit upper"),
            ("UrbanLoom Leather Chelsea Boots", "fashion", 3, 6499, 8299, false, "Full-grain leather with Goodyear-inspired welt"),
            ("Solstice Cashmere Blend Scarf", "accessories", 4, 1899, 2499, false, "Soft brushed finish in neutral tones"),

            // Home & Kitchen (8)
            ("Brevity Pour-Over Coffee Maker", "kitchen-appliances", 6, 4999, 6499, true, "Precision temperature kettle and glass carafe"),
            ("Brevity Digital Air Fryer 5.5L", "kitchen-appliances", 6, 7499, 9999, true, "8 preset modes with non-stick ceramic basket"),
            ("Brevity Tri-Ply Chef Pan 28cm", "home-kitchen", 6, 2899, 3799, false, "Induction-ready stainless cookware"),
            ("Brevity Smart Espresso Machine", "kitchen-appliances", 6, 24999, 29999, false, "15-bar Italian pump with steam wand"),
            ("Luminary Desk Lamp Pro", "home-kitchen", 9, 3299, 4299, false, "Stepless dimming, CRI 97+, auto ambient sensor"),
            ("Zenith HEPA Air Purifier H13", "home-kitchen", 11, 11999, 14999, true, "Covers 550 sq ft with whisper-quiet night mode"),
            ("Brevity Insulated Tumbler 900ml", "home-kitchen", 6, 1299, 1699, false, "Vacuum stainless steel keeps drinks cold 24h"),
            ("Brevity Robotic Vacuum S2", "home-kitchen", 6, 21999, 27999, false, "LiDAR mapping, mop mode, auto-dock charging"),

            // Sports & Fitness (6)
            ("AeroFit Pro Yoga Mat 6mm", "sports-fitness", 5, 1999, 2599, false, "Natural rubber non-slip alignment mat"),
            ("AeroFit Adjustable Dumbbells 24kg", "sports-fitness", 5, 14999, 18999, true, "Quick-dial weight system saves home gym space"),
            ("AeroFit Fitness Tracker Band 8", "sports-fitness", 5, 3499, 4499, false, "SpO2, sleep coaching, 14-day battery"),
            ("AeroFit Trail Hydration Pack", "sports-fitness", 5, 2899, 3699, false, "Lightweight 12L running vest with 2L bladder"),
            ("Velocity Carbon Badminton Racket", "sports-fitness", 2, 4299, 5499, false, "Ultra-light isometric head frame"),
            ("AeroFit Massage Gun Mini", "sports-fitness", 5, 4999, 6499, false, "4 speed percussion recovery tool"),

            // Beauty & Care (4)
            ("Solstice Vitamin C Serum 30ml", "beauty-care", 4, 1199, 1599, false, "15% stabilized glow serum for daily care"),
            ("Solstice SPF 50 Matte Fluid", "beauty-care", 4, 799, 999, false, "Zero white-cast broad-spectrum sunscreen"),
            ("Luminary Ionic Hair Dryer", "beauty-care", 9, 5499, 6999, false, "High-speed brushless motor, low heat damage"),
            ("Solstice Hydration Barrier Cream", "beauty-care", 4, 999, 1299, false, "Ceramide + hyaluronic acid daily moisturizer"),

            // Books (4)
            ("Clean Architecture in Practice", "books", 8, 899, 1199, false, "Hardcover guide to modular enterprise systems"),
            ("Designing Data-Intensive Apps", "books", 8, 1299, 1599, true, "Reliable, scalable, maintainable systems"),
            ("Modern C# & .NET 8 Handbook", "books", 8, 999, 1299, false, "Production patterns for cloud-native APIs"),
            ("Angular Signals & Standalone UI", "books", 8, 849, 1099, false, "Frontend architecture for enterprise apps"),

            // Gaming & Accessories (4)
            ("Velocity Mechanical Keyboard 75%", "gaming", 2, 7999, 9999, true, "Hot-swappable linear switches, PBT keycaps"),
            ("Velocity UltraLight Wireless Mouse", "gaming", 2, 5499, 6999, false, "54g esports sensor with 8K polling dongle"),
            ("PulseGear 7.1 Surround Headset", "gaming", 7, 6499, 7999, false, "Memory foam earcups, detachable boom mic"),
            ("UrbanLoom Minimalist Tech Backpack", "accessories", 3, 4499, 5999, true, "Weatherproof 22L carry with padded 16-inch sleeve")
        ];

        var products = new List<Product>(catalog.Length);
        var idx = 1;
        foreach (var item in catalog)
        {
            var slug = item.Name.ToLowerInvariant()
                .Replace("&", "and")
                .Replace("%", "pct")
                .Replace("'", "")
                .Replace(".", "-")
                .Replace(" ", "-");
            var sku = $"SS-{item.CatSlug[..3].ToUpperInvariant()}-{idx:000}";

            Discount? discount = item.CatSlug switch
            {
                "smartphones" or "laptops" or "audio" => discounts[0],
                "mens-wear" or "womens-wear" => discounts[1],
                "kitchen-appliances" => discounts[2],
                _ => null
            };

            var product = new Product
            {
                Name = item.Name,
                Slug = $"{slug}-{idx}",
                Sku = sku,
                ShortDescription = item.ShortDesc,
                Description = $"{item.Name} — {item.ShortDesc}. Built with premium materials, backed by official warranty, fast doorstep delivery across India, and hassle-free 10-day returns.",
                BasePrice = item.Price,
                CompareAtPrice = item.CompareAt,
                TaxRatePercent = item.CatSlug == "books" ? 0m : 18.00m,
                WeightKg = Math.Round((decimal)(0.2 + rng.NextDouble() * 3.5), 2),
                IsFeatured = item.Featured,
                IsActive = true,
                AverageRating = Math.Round((decimal)(3.9 + rng.NextDouble() * 1.1), 1),
                ReviewCount = rng.Next(4, 180),
                CategoryId = cat[item.CatSlug].Id,
                BrandId = brands[item.BrandIdx].Id,
                DiscountId = discount?.Id,
                SpecificationsJson = JsonSerializer.Serialize(new
                {
                    Warranty = item.CatSlug == "books" ? "N/A" : "1 Year Official Warranty",
                    ReturnPolicy = "10 Days Replacement / Return",
                    Origin = "Global / India Fulfilled"
                }),
                Images =
                [
                    new ProductImage
                    {
                        ImageUrl = ResolveStudioImageUrl(item.CatSlug, item.Name),
                        AltText = item.Name,
                        DisplayOrder = 1,
                        IsPrimary = true
                    },
                    new ProductImage
                    {
                        ImageUrl = ResolveStudioImageUrl(item.CatSlug, item.Name),
                        AltText = $"{item.Name} studio view",
                        DisplayOrder = 2,
                        IsPrimary = false
                    }
                ]
            };

            if (item.CatSlug is "mens-wear" or "womens-wear" or "fashion")
            {
                string[] sizes = ["S", "M", "L", "XL"];
                foreach (var size in sizes)
                {
                    product.Variants.Add(new ProductVariant
                    {
                        Sku = $"{sku}-{size}",
                        Name = $"Size {size}",
                        Size = size,
                        Color = "Obsidian",
                        PriceAdjustment = 0,
                        IsActive = true
                    });
                }
            }
            else if (item.CatSlug is "smartphones" or "laptops")
            {
                product.Variants.Add(new ProductVariant { Sku = $"{sku}-STD", Name = "Graphite / Standard", Color = "Graphite", PriceAdjustment = 0, IsActive = true });
                product.Variants.Add(new ProductVariant { Sku = $"{sku}-PRO", Name = "Silver / Extended Storage", Color = "Silver", PriceAdjustment = 8000, IsActive = true });
            }

            products.Add(product);
            idx++;
        }

        dbContext.Products.AddRange(products);
        await dbContext.SaveChangesAsync(ct);
        return products;
    }

    private async Task SeedInventoryAsync(List<Warehouse> warehouses, List<Product> products, CancellationToken ct)
    {
        var rng = new Random(99);
        var items = new List<InventoryItem>();

        for (var i = 0; i < products.Count; i++)
        {
            var product = products[i];
            var wh = warehouses[i % warehouses.Count];
            var onHand = i % 9 == 0 ? 5 : rng.Next(20, 120); // Intentionally low stock on every 9th item

            if (product.Variants.Count > 0)
            {
                foreach (var variant in product.Variants)
                {
                    var qty = Math.Max(4, onHand / 2);
                    items.Add(new InventoryItem
                    {
                        WarehouseId = wh.Id,
                        ProductId = product.Id,
                        ProductVariantId = variant.Id,
                        QuantityOnHand = qty,
                        QuantityReserved = 0,
                        ReorderLevel = 10,
                        BinLocation = $"A-{(i % 12) + 1:00}-{rng.Next(1, 9)}"
                    });
                }
            }
            else
            {
                items.Add(new InventoryItem
                {
                    WarehouseId = wh.Id,
                    ProductId = product.Id,
                    QuantityOnHand = onHand,
                    QuantityReserved = 0,
                    ReorderLevel = 10,
                    BinLocation = $"B-{(i % 12) + 1:00}-{rng.Next(1, 9)}"
                });
            }
        }

        dbContext.Inventory.AddRange(items);
        await dbContext.SaveChangesAsync(ct);

        var txns = items.Select(inv => new StockTransaction
        {
            InventoryId = inv.Id,
            TransactionType = StockTransactionType.Inbound,
            QuantityChange = inv.QuantityOnHand,
            QuantityBefore = 0,
            QuantityAfter = inv.QuantityOnHand,
            ReferenceType = "SeedOpeningBalance",
            Notes = "Initial warehouse stock allocation",
            CreatedBy = "system"
        }).ToList();

        dbContext.StockTransactions.AddRange(txns);
        await dbContext.SaveChangesAsync(ct);
    }

    private async Task SeedAddressesOrdersAndReviewsAsync(
        List<User> users,
        List<Product> products,
        List<Warehouse> warehouses,
        List<Coupon> coupons,
        CancellationToken ct)
    {
        var customers = users.Where(u => u.Email.EndsWith("@example.com")).ToList();
        var addresses = new List<Address>();
        foreach (var customer in customers)
        {
            addresses.Add(new Address
            {
                UserId = customer.Id,
                Label = "Home",
                FullName = $"{customer.FirstName} {customer.LastName}",
                PhoneNumber = customer.PhoneNumber ?? "+91-9000000000",
                AddressLine1 = "42 Residency Avenue, Indiranagar",
                City = "Bengaluru",
                State = "Karnataka",
                PostalCode = "560038",
                Country = "India",
                AddressType = AddressType.Both,
                IsDefaultShipping = true,
                IsDefaultBilling = true
            });
        }
        dbContext.Addresses.AddRange(addresses);
        await dbContext.SaveChangesAsync(ct);

        // Seed 4 realistic sample orders
        var orderDefs = new (int CustIdx, int ProdIdx, int Qty, OrderStatus Status, string OrderNo, int DaysAgo)[]
        {
            (0, 0, 1, OrderStatus.Delivered, "SS-2026-10001", 18),
            (0, 8, 1, OrderStatus.Shipped, "SS-2026-10002", 4),
            (1, 28, 2, OrderStatus.Processing, "SS-2026-10003", 2),
            (2, 4, 1, OrderStatus.Confirmed, "SS-2026-10004", 1)
        };

        foreach (var def in orderDefs)
        {
            var customer = customers[def.CustIdx];
            var product = products[def.ProdIdx];
            var addr = addresses[def.CustIdx];
            var subTotal = product.BasePrice * def.Qty;
            var tax = Math.Round(subTotal * (product.TaxRatePercent / 100m), 2);
            var shipping = subTotal >= 999 ? 0m : 79m;
            var total = subTotal + tax + shipping;
            var placedAt = DateTimeOffset.UtcNow.AddDays(-def.DaysAgo);

            var order = new Order
            {
                OrderNumber = def.OrderNo,
                UserId = customer.Id,
                Status = def.Status,
                Currency = "INR",
                SubTotal = subTotal,
                DiscountAmount = 0,
                TaxAmount = tax,
                ShippingFee = shipping,
                TotalAmount = total,
                ShippingAddressJson = JsonSerializer.Serialize(new
                {
                    addr.FullName,
                    addr.PhoneNumber,
                    addr.AddressLine1,
                    addr.City,
                    addr.State,
                    addr.PostalCode,
                    addr.Country
                }),
                DeliveredAt = def.Status == OrderStatus.Delivered ? placedAt.AddDays(3) : null,
                CreatedAt = placedAt,
                Items =
                [
                    new OrderItem
                    {
                        ProductId = product.Id,
                        WarehouseId = warehouses[0].Id,
                        ProductNameSnapshot = product.Name,
                        SkuSnapshot = product.Sku,
                        ProductImageSnapshot = product.Images.FirstOrDefault()?.ImageUrl,
                        Quantity = def.Qty,
                        UnitPrice = product.BasePrice,
                        TaxRatePercent = product.TaxRatePercent,
                        TaxAmount = tax,
                        LineTotal = subTotal + tax
                    }
                ],
                StatusHistory =
                [
                    new OrderStatusHistory { ToStatus = OrderStatus.PendingPayment, Notes = "Order created", ChangedAt = placedAt, ChangedBy = customer.Email },
                    new OrderStatusHistory { FromStatus = OrderStatus.PendingPayment, ToStatus = OrderStatus.Confirmed, Notes = "Payment captured", ChangedAt = placedAt.AddMinutes(2), ChangedBy = "system" }
                ]
            };

            if (def.Status >= OrderStatus.Shipped)
            {
                order.Shipments.Add(new Shipment
                {
                    WarehouseId = warehouses[0].Id,
                    TrackingNumber = $"TRK-{def.OrderNo}",
                    CarrierName = "BlueDart Express",
                    Status = def.Status == OrderStatus.Delivered ? ShipmentStatus.Delivered : ShipmentStatus.InTransit,
                    EstimatedDeliveryDate = placedAt.AddDays(4),
                    ShippedAt = placedAt.AddDays(1),
                    DeliveredAt = def.Status == OrderStatus.Delivered ? placedAt.AddDays(3) : null,
                    TrackingEvents =
                    [
                        new ShipmentTracking { Status = ShipmentStatus.PickedUp, Location = "Mumbai Hub", Description = "Package picked up from warehouse", EventTime = placedAt.AddDays(1) },
                        new ShipmentTracking { Status = ShipmentStatus.InTransit, Location = "Bengaluru Sort Facility", Description = "Arrived at destination city hub", EventTime = placedAt.AddDays(2) }
                    ]
                });
            }

            order.Payments.Add(new Payment
            {
                Provider = PaymentProvider.Mock,
                Status = PaymentStatus.Captured,
                IdempotencyKey = $"seed-{def.OrderNo}",
                GatewayOrderId = $"mock_order_{def.OrderNo}",
                GatewayPaymentId = $"mock_pay_{def.OrderNo}",
                Amount = total,
                Currency = "INR",
                SignatureVerified = true,
                PaidAt = placedAt.AddMinutes(2),
                Transactions =
                [
                    new PaymentTransaction
                    {
                        TransactionType = PaymentTransactionType.Capture,
                        Status = PaymentStatus.Captured,
                        Amount = total,
                        Currency = "INR",
                        GatewayReference = $"mock_pay_{def.OrderNo}",
                        RawResponseSummary = "Development seed capture"
                    }
                ]
            });

            dbContext.Orders.Add(order);
        }

        // Seed realistic product reviews
        var reviews = new List<ProductReview>
        {
            new() { ProductId = products[0].Id, UserId = customers[0].Id, Rating = 5, Title = "Flagship perfection", Comment = "Camera quality and battery life exceeded expectations. Super fast delivery!", IsVerifiedPurchase = true, Status = ReviewStatus.Approved, HelpfulCount = 14 },
            new() { ProductId = products[8].Id, UserId = customers[1].Id, Rating = 5, Title = "Incredible noise cancellation", Comment = "Blocks out office and flight noise effortlessly. Very comfortable for long sessions.", IsVerifiedPurchase = true, Status = ReviewStatus.Approved, HelpfulCount = 9 },
            new() { ProductId = products[28].Id, UserId = customers[2].Id, Rating = 4, Title = "Great morning ritual upgrade", Comment = "Temperature control is spot on. Sleek finish on the kitchen counter.", IsVerifiedPurchase = true, Status = ReviewStatus.Approved, HelpfulCount = 6 },
            new() { ProductId = products[4].Id, UserId = customers[0].Id, Rating = 5, Title = "Developer dream machine", Comment = "Compiles large .NET solutions instantly and the OLED display is razor sharp.", IsVerifiedPurchase = true, Status = ReviewStatus.Approved, HelpfulCount = 21 },
            new() { ProductId = products[48].Id, UserId = customers[1].Id, Rating = 5, Title = "Must-read architecture book", Comment = "Clear, pragmatic guidance with real-world trade-offs explained well.", IsVerifiedPurchase = false, Status = ReviewStatus.Approved, HelpfulCount = 11 }
        };
        dbContext.ProductReviews.AddRange(reviews);

        await dbContext.SaveChangesAsync(ct);
    }

    private static string ResolveStudioImageUrl(string catSlug, string name)
    {
        var lower = name.ToLowerInvariant();
        if (lower.Contains("watch") || lower.Contains("band")) return "/images/products/smartwatch.jpg";
        if (lower.Contains("backpack") || lower.Contains("bag") || lower.Contains("pack")) return "/images/products/backpack.jpg";
        if (lower.Contains("sneaker") || lower.Contains("boot")) return "/images/products/sneakers.jpg";
        if (lower.Contains("keyboard") || lower.Contains("mouse") || catSlug == "gaming") return "/images/products/keyboard.jpg";
        return catSlug switch
        {
            "smartphones" => "/images/products/smartphone.jpg",
            "laptops" => "/images/products/laptop.jpg",
            "audio" => "/images/products/headphones.jpg",
            "mens-wear" or "womens-wear" or "fashion" => "/images/products/apparel.jpg",
            "home-kitchen" or "kitchen-appliances" => "/images/products/kitchen.jpg",
            "books" => "/images/products/book.jpg",
            "sports-fitness" => "/images/products/sneakers.jpg",
            "accessories" => "/images/products/backpack.jpg",
            _ => "/images/products/smartphone.jpg"
        };
    }
}

