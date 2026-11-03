using DoGholoha.Application.Common;
using DoGholoha.Domain.Entities;
using DoGholoha.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DoGholoha.Infrastructure.Persistence.Seed;

public static class StoreSeed
{
    public static async Task InitializeAsync(AppDbContext db, ILogger logger)
    {
        await db.Database.EnsureCreatedAsync();
        await EnsureSchemaAsync(db, logger);

        var catalog = CreateProducts();
        if (!await db.Products.AnyAsync())
        {
            await db.Products.AddRangeAsync(catalog);
            await db.SaveChangesAsync();
            logger.LogInformation("Store seed completed with {Count} products.", catalog.Count);
        }
        else
        {
            await UpgradeProductImagesAsync(db, logger);
            var slugs = await db.Products.Select(p => p.Slug).ToListAsync();
            var missing = catalog.Where(p => !slugs.Contains(p.Slug)).ToList();
            if (missing.Count > 0)
            {
                await db.Products.AddRangeAsync(missing);
                await db.SaveChangesAsync();
                logger.LogInformation("Added {Count} catalog products.", missing.Count);
            }
        }

        await EnsureCodesAsync(db, logger);
        await EnsureCustomersAsync(db, logger);
    }

    private static async Task UpgradeProductImagesAsync(AppDbContext db, ILogger logger)
    {
        var products = await db.Products.ToListAsync();
        var changed = 0;
        foreach (var p in products)
        {
            if (p.StoreZone == "catalog") continue;
            var target = $"/images/products/{p.Slug}.jpg";
            if (!string.Equals(p.ImageUrl, target, StringComparison.OrdinalIgnoreCase)
                && (string.IsNullOrWhiteSpace(p.ImageUrl)
                    || p.ImageUrl.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)
                    || p.ImageUrl.Contains("/images/products/", StringComparison.OrdinalIgnoreCase)))
            {
                if (p.ImageUrl?.Contains("/images/uploads/", StringComparison.OrdinalIgnoreCase) == true)
                    continue;
                p.ImageUrl = target;
                p.UpdatedAt = DateTime.UtcNow;
                changed++;
            }
        }
        if (changed > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Updated ImageUrl for {Count} products to JPG catalog photos.", changed);
        }
    }

    private static async Task EnsureSchemaAsync(AppDbContext db, ILogger logger)
    {
        try
        {
            var provider = db.Database.ProviderName ?? "";
            if (provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                var conn = db.Database.GetDbConnection();
                if (conn.State != System.Data.ConnectionState.Open)
                    await conn.OpenAsync();
                var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA table_info('Products');";
                    await using var reader = await cmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                        columns.Add(reader["name"]?.ToString() ?? "");
                }
                if (!columns.Contains("GalleryUrls"))
                {
                    await db.Database.ExecuteSqlRawAsync("ALTER TABLE Products ADD COLUMN GalleryUrls TEXT NOT NULL DEFAULT '';");
                    logger.LogInformation("Added GalleryUrls column (SQLite).");
                }
                if (!columns.Contains("Code"))
                {
                    await db.Database.ExecuteSqlRawAsync("ALTER TABLE Products ADD COLUMN Code TEXT NOT NULL DEFAULT '';");
                    logger.LogInformation("Added Code column (SQLite).");
                }
            }
            else
            {
                await db.Database.ExecuteSqlRawAsync("""
                    IF COL_LENGTH('Products', 'GalleryUrls') IS NULL
                        ALTER TABLE Products ADD GalleryUrls nvarchar(2000) NOT NULL CONSTRAINT DF_Products_GalleryUrls DEFAULT('');
                    IF COL_LENGTH('Products', 'Code') IS NULL
                        ALTER TABLE Products ADD Code nvarchar(32) NOT NULL CONSTRAINT DF_Products_Code DEFAULT('');
                    """);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Schema ensure for product columns skipped/failed.");
        }
    }

    private static async Task EnsureCodesAsync(AppDbContext db, ILogger logger)
    {
        var wanted = CreateProducts().ToDictionary(p => p.Slug, p => p.Code, StringComparer.OrdinalIgnoreCase);
        var products = await db.Products.Include(p => p.Variants).ToListAsync();
        var used = new HashSet<string>(
            products.Where(p => !string.IsNullOrWhiteSpace(p.Code)).Select(p => p.Code),
            StringComparer.OrdinalIgnoreCase);
        var changed = 0;

        foreach (var p in products.OrderBy(p => p.CreatedAt).ThenBy(p => p.Slug))
        {
            if (string.IsNullOrWhiteSpace(p.Code))
            {
                if (wanted.TryGetValue(p.Slug, out var mapped) && !used.Contains(mapped))
                    p.Code = mapped;
                else
                    p.Code = ProductCodes.Next(used);
                used.Add(p.Code);
                changed++;
            }
            else
            {
                var bare = ProductCodes.Normalize(p.Code);
                if (bare.Length > 0 && !string.Equals(p.Code, bare, StringComparison.Ordinal))
                {
                    used.Remove(p.Code);
                    if (used.Contains(bare)) bare = ProductCodes.Next(used);
                    p.Code = bare;
                    used.Add(p.Code);
                    changed++;
                }
            }

            foreach (var v in p.Variants)
            {
                var expected = $"{p.Code}-{v.Size}".ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(v.Sku) || !v.Sku.StartsWith(p.Code, StringComparison.OrdinalIgnoreCase))
                {
                    v.Sku = expected;
                    changed++;
                }
            }
        }

        if (changed > 0)
        {
            await db.SaveChangesAsync();
            logger.LogInformation("Assigned product codes and variant SKUs ({Count} updates).", changed);
        }

        try
        {
            var provider = db.Database.ProviderName ?? "";
            if (provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase))
                await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS IX_Products_Code ON Products(Code);");
            else
                await db.Database.ExecuteSqlRawAsync("""
                    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Products_Code' AND object_id = OBJECT_ID('Products'))
                        CREATE UNIQUE INDEX IX_Products_Code ON Products(Code);
                    """);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Unique index for product codes was not created.");
        }
    }

    private static async Task EnsureCustomersAsync(AppDbContext db, ILogger logger)
    {
        if (await db.Customers.AnyAsync()) return;

        var products = await db.Products.Include(p => p.Variants).Where(p => p.IsActive).OrderBy(p => p.Code).ToListAsync();
        if (products.Count == 0) return;

        var people = new (string Name, string Phone, string Email, string City, string Province, string Street)[]
        {
            ("آرمان رضایی", "09121234001", "arman.rezaei@example.com", "تهران", "تهران", "سعادت‌آباد، سرو غربی، پلاک ۱۲"),
            ("نوید کریمی", "09121234002", "navid.karimi@example.com", "تهران", "تهران", "ونک، ملاصدرا، پلاک ۴۸"),
            ("کیان مرادی", "09131234003", "kian.moradi@example.com", "اصفهان", "اصفهان", "چهارباغ بالا، کوچه بهار، پلاک ۷"),
            ("سهیل احمدی", "09171234004", "soheil.ahmadi@example.com", "شیراز", "فارس", "ستارخان، کوچه ۸، پلاک ۲۱"),
            ("پارسا نوری", "09151234005", "parsa.nouri@example.com", "مشهد", "خراسان رضوی", "احمدآباد، پلاک ۱۵"),
            ("دانیال حسینی", "09141234006", "danial.hosseini@example.com", "تبریز", "آذربایجان شرقی", "ولیعصر، پلاک ۳۳"),
            ("یاسین محمدی", "09121234007", "yasin.mohammadi@example.com", "تهران", "تهران", "پاسداران، بوستان سوم، پلاک ۹"),
            ("رادین اکبری", "09111234008", "radin.akbari@example.com", "رشت", "گیلان", "گلسار، پلاک ۱۸"),
            ("ماهان قاسمی", "09131234009", "mahan.ghasemi@example.com", "کرج", "البرز", "گوهردشت، پلاک ۵۶"),
            ("آریا جعفری", "09171234010", "arya.jafari@example.com", "شیراز", "فارس", "معالی‌آباد، پلاک ۴"),
            ("سینا رحیمی", "09121234011", "sina.rahimi@example.com", "تهران", "تهران", "جردن، پلاک ۲۷"),
            ("هومن شریفی", "09361234012", "hooman.sharifi@example.com", "یزد", "یزد", "صفائیه، پلاک ۱۱")
        };

        var customers = new List<Customer>();
        foreach (var person in people)
        {
            var customer = new Customer
            {
                FullName = person.Name,
                Phone = person.Phone,
                Email = person.Email,
                CreatedAt = DateTime.UtcNow.AddDays(-40)
            };
            customer.Addresses.Add(new Address
            {
                Title = "منزل",
                Province = person.Province,
                City = person.City,
                Street = person.Street,
                PostalCode = "19" + person.Phone[^5..],
                Plaque = "12",
                IsDefault = true
            });
            customers.Add(customer);
        }

        await db.Customers.AddRangeAsync(customers);
        await db.SaveChangesAsync();

        var statuses = new[]
        {
            OrderStatus.Delivered, OrderStatus.Shipped, OrderStatus.Paid, OrderStatus.Processing,
            OrderStatus.AwaitingPayment, OrderStatus.Delivered, OrderStatus.Paid, OrderStatus.Cancelled,
            OrderStatus.Shipped, OrderStatus.Processing, OrderStatus.Delivered, OrderStatus.Paid
        };

        for (var i = 0; i < customers.Count; i++)
        {
            var customer = customers[i];
            var address = customer.Addresses.First();
            var first = products[(i * 3) % products.Count];
            var second = products[(i * 3 + 5) % products.Count];
            var ship = i % 2 == 0 ? 45_000m : 65_000m;
            var provider = i % 2 == 0 ? ShippingProvider.Snapp : ShippingProvider.Tipax;
            var items = new List<OrderItem>
            {
                Line(first, 1),
                Line(second, i % 3 == 0 ? 2 : 1)
            };
            var sub = items.Sum(x => x.UnitPrice * x.Quantity);
            var status = statuses[i];
            var when = DateTime.UtcNow.AddDays(-2 - i * 2);
            var order = new Order
            {
                OrderNumber = $"DG-88{(i + 1):000}",
                CustomerId = customer.Id,
                GuestName = customer.FullName,
                GuestPhone = customer.Phone,
                GuestEmail = customer.Email,
                Status = status,
                SubTotal = sub,
                ShippingCost = ship,
                Total = sub + ship,
                ShippingProvince = address.Province,
                ShippingCity = address.City,
                ShippingStreet = address.Street,
                ShippingPostalCode = address.PostalCode,
                ShippingProvider = provider,
                Notes = i % 4 == 0 ? "تحویل بعدازظهر" : null,
                CreatedAt = when,
                Items = items
            };

            var paid = status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered;
            order.Payment = new Payment
            {
                Amount = order.Total,
                Status = paid ? PaymentStatus.Succeeded : status == OrderStatus.Cancelled ? PaymentStatus.Cancelled : PaymentStatus.Pending,
                Gateway = "Zarinpal",
                Authority = $"A{100000 + i}",
                RefId = paid ? $"{500000 + i}" : null,
                PaidAt = paid ? when.AddMinutes(12) : null,
                GatewayMessage = paid ? "پرداخت موفق" : "در انتظار"
            };
            if (status is OrderStatus.Shipped or OrderStatus.Delivered)
            {
                order.Shipment = new Shipment
                {
                    Provider = provider,
                    TrackingCode = provider == ShippingProvider.Snapp ? $"SNP{88000 + i}" : $"TPX{88000 + i}",
                    Status = status == OrderStatus.Delivered ? "Delivered" : "Shipped",
                    Cost = ship,
                    ShippedAt = when.AddDays(1),
                    EstimatedDelivery = when.AddDays(provider == ShippingProvider.Snapp ? 2 : 4)
                };
            }

            await db.Orders.AddAsync(order);
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded {Customers} customers and {Orders} orders.", customers.Count, customers.Count);
    }

    private static OrderItem Line(Product product, int quantity) => new()
    {
        ProductId = product.Id,
        ProductName = product.Name,
        Size = product.Variants.FirstOrDefault()?.Size,
        Color = "اصلی",
        Quantity = quantity,
        UnitPrice = product.Price
    };

    private static List<Product> CreateProducts()
    {
        var list = new List<Product>();
        var photoCursor = 0;

        void Add(string code, string name, string slug, string desc, ProductCategory cat, decimal price, decimal? compare,
            string color, bool featured, int stock, float x, float y, float z, string zone, string? image, params string[] sizes)
        {
            var p = new Product
            {
                Name = name,
                NameEn = slug,
                Slug = slug,
                Code = ProductCodes.Normalize(code),
                Description = desc,
                Category = cat,
                Price = price,
                CompareAtPrice = compare,
                ImageUrl = image ?? $"/images/products/{slug}.jpg",
                GalleryUrls = "",
                ColorHex = color,
                IsFeatured = featured,
                Stock = stock,
                StorePosX = x,
                StorePosY = y,
                StorePosZ = z,
                StoreZone = zone
            };
            foreach (var size in sizes)
            {
                p.Variants.Add(new ProductVariant
                {
                    Size = size,
                    Color = "اصلی",
                    Sku = $"{ProductCodes.Normalize(code)}-{size}".ToUpperInvariant(),
                    Stock = Math.Max(1, stock / Math.Max(sizes.Length, 1))
                });
            }
            list.Add(p);
        }

        string Shot(ProductCategory cat)
        {
            string[] set = cat switch
            {
                ProductCategory.Clothing => ["linen-shirt", "oversized-tee", "cream-hoodie"],
                ProductCategory.Pants => ["graphite-joggers", "straight-jeans", "khaki-cargo"],
                ProductCategory.Sneakers => ["white-runner", "leather-sneaker", "olive-high"],
                ProductCategory.Jacket => ["charcoal-coat", "blue-windbreaker"],
                ProductCategory.Glasses => ["gold-sunglasses", "clear-frame"],
                ProductCategory.Watch => ["silver-watch"],
                ProductCategory.Socks => ["sock-pack"],
                ProductCategory.Hat => ["logo-cap"],
                ProductCategory.Belt => ["brown-belt"],
                _ => ["cashmere-scarf"]
            };
            var slug = set[photoCursor % set.Length];
            photoCursor++;
            return $"/images/products/{slug}.jpg";
        }

        Add("DG-1001", "پیراهن لینن دو قلوها", "linen-shirt", "پیراهن لینن سبک و خنک با برش آزاد، مناسب فصل گرم.", ProductCategory.Clothing, 1_890_000, 2_200_000, "#c4a484", true, 40, -6f, 1.2f, -2f, "clothing", null, "S", "M", "L", "XL");
        Add("DG-1002", "تی‌شرت اورسایز مشکی", "oversized-tee", "تی‌شرت نخی اورسایز با چاپ مینیمال.", ProductCategory.Clothing, 790_000, null, "#1a1a1a", true, 60, -6f, 1.2f, 0f, "clothing", null, "S", "M", "L", "XL");
        Add("DG-1003", "هودی کرم مخمل", "cream-hoodie", "هودی مخمل نرم با کلاه دوبل.", ProductCategory.Clothing, 2_450_000, 2_800_000, "#e8dcc8", true, 25, -6f, 1.2f, 2f, "clothing", null, "M", "L", "XL");
        Add("DG-1004", "شلوار اسلش گرافیت", "graphite-joggers", "شلوار اسلش کشی راحت برای استفاده روزانه.", ProductCategory.Pants, 1_650_000, null, "#4a4a4a", true, 35, 6f, 1.2f, -2f, "pants", null, "30", "32", "34", "36");
        Add("DG-1005", "شلوار جین راسته", "straight-jeans", "جین راسته کلاسیک ایندیگو.", ProductCategory.Pants, 2_100_000, 2_400_000, "#1e3a5f", false, 30, 6f, 1.2f, 0f, "pants", null, "30", "32", "34", "36");
        Add("DG-1006", "کارگو خاکی", "khaki-cargo", "شلوار کارگو چندجیب با برش راحت.", ProductCategory.Pants, 1_980_000, null, "#9a8b6e", false, 28, 6f, 1.2f, 2f, "pants", null, "30", "32", "34");
        Add("DG-1007", "کتونی رانینگ سفید", "white-runner", "کتونی سبک با کفی ارتجاعی.", ProductCategory.Sneakers, 3_200_000, 3_600_000, "#f5f5f5", true, 20, 0f, 0.4f, -4f, "sneakers", null, "40", "41", "42", "43", "44");
        Add("DG-1008", "اسنیکر چرمی مشکی", "leather-sneaker", "اسنیکر چرم طبیعی با زیره مقاوم.", ProductCategory.Sneakers, 4_500_000, null, "#111111", true, 15, 1.5f, 0.4f, -4f, "sneakers", null, "40", "41", "42", "43");
        Add("DG-1009", "کتونی های‌تاپ زیتونی", "olive-high", "های‌تاپ اسپرت زیتونی.", ProductCategory.Sneakers, 3_750_000, 4_100_000, "#556b2f", false, 18, -1.5f, 0.4f, -4f, "sneakers", null, "41", "42", "43", "44");
        Add("DG-1010", "عینک آفتابی طلایی", "gold-sunglasses", "فریم طلایی با لنز UV400.", ProductCategory.Glasses, 1_250_000, null, "#d4af37", true, 40, -2f, 1.0f, 3f, "accessories", null, "Free");
        Add("DG-1011", "عینک شفاف مینیمال", "clear-frame", "فریم شفاف سبک برای استفاده روزمره.", ProductCategory.Glasses, 980_000, 1_150_000, "#e0e0e0", false, 35, 0f, 1.0f, 3f, "accessories", null, "Free");
        Add("DG-1012", "ساعت استیل نقره‌ای", "silver-watch", "ساعت استیل ضدآب با صفحه مینیمال.", ProductCategory.Watch, 5_800_000, null, "#c0c0c0", true, 12, 2f, 1.0f, 3f, "accessories", null, "Free");
        Add("DG-1013", "پک جوراب نخی ۳تایی", "sock-pack", "سه جفت جوراب نخی روزمره.", ProductCategory.Socks, 320_000, null, "#8b7355", false, 80, -4f, 0.8f, 4.5f, "side", null, "Free");
        Add("DG-1014", "کلاه بیسبال لوگو", "logo-cap", "کلاه کتان با لوگوی دو قلوها.", ProductCategory.Hat, 650_000, null, "#2c2c2c", false, 45, -2f, 0.8f, 4.5f, "side", null, "Free");
        Add("DG-1015", "کمربند چرم قهوه‌ای", "brown-belt", "کمربند چرم گاوی با سگک مات.", ProductCategory.Belt, 890_000, null, "#6b4423", false, 30, 0f, 0.8f, 4.5f, "side", null, "85", "90", "95", "100");
        Add("DG-1016", "کت پشمی ذغالی", "charcoal-coat", "کت پشمی زمستانه با آستر نرم.", ProductCategory.Jacket, 6_900_000, 7_800_000, "#36454f", true, 10, 4f, 1.4f, 4.5f, "side", null, "M", "L", "XL");
        Add("DG-1017", "بادگیر نایلونی آبی", "blue-windbreaker", "بادگیر سبک ضدآب برای هوای متغیر.", ProductCategory.Jacket, 2_750_000, null, "#1e4d8c", false, 22, 2f, 1.4f, 4.5f, "side", null, "S", "M", "L");
        Add("DG-1018", "شال گردن کشمیر", "cashmere-scarf", "شال کشمیر نرم با بافت ریز.", ProductCategory.Accessories, 1_450_000, null, "#c19a6b", false, 25, 4.5f, 0.8f, -1f, "side", null, "Free");

        void Extra(string code, string name, string slug, string desc, ProductCategory cat, decimal price, decimal? compare, string color, bool featured, int stock, params string[] sizes)
            => Add(code, name, slug, desc, cat, price, compare, color, featured, stock, 0, 0, 0, "catalog", Shot(cat), sizes);

        Extra("DG-1019", "پولوشرت سفید پیکه", "polo-white", "پولوشرت پیکه با یقه بافتنی و برش منظم.", ProductCategory.Clothing, 1_450_000, 1_690_000, "#f4f1ea", true, 36, "S", "M", "L", "XL");
        Extra("DG-1020", "پیراهن آکسفورد سرمه‌ای", "oxford-navy", "پیراهن آکسفورد سرمه‌ای مناسب کت و شلوار غیررسمی.", ProductCategory.Clothing, 1_980_000, null, "#1d2a44", false, 28, "S", "M", "L", "XL");
        Extra("DG-1021", "تی‌شرت راه‌راه خاکستری", "stripe-tee", "تی‌شرت راه‌راه نازک با یقه گرد.", ProductCategory.Clothing, 690_000, null, "#8d8f93", false, 54, "S", "M", "L", "XL");
        Extra("DG-1022", "بافت یقه گرد زغالی", "knit-charcoal", "بافت ریزبافت زغالی برای هوای خنک.", ProductCategory.Clothing, 2_150_000, 2_450_000, "#3a3f45", true, 20, "M", "L", "XL");
        Extra("DG-1023", "پیراهن فلانل چهارخانه", "flannel-check", "فلانل چهارخانه نرم با دکمه‌های مات.", ProductCategory.Clothing, 1_720_000, null, "#6e4b3a", false, 24, "M", "L", "XL");
        Extra("DG-1024", "تی‌شرت یقه هلالی کرم", "henley-cream", "هنلی کرم با سه دکمه و پارچه شسته.", ProductCategory.Clothing, 860_000, null, "#e6d7c3", false, 40, "S", "M", "L", "XL");
        Extra("DG-1025", "سویشرت زیپ‌دار مشکی", "zip-sweat", "سویشرت سنگین زیپ‌دار با جیب کانگورویی.", ProductCategory.Clothing, 1_890_000, 2_150_000, "#161616", true, 30, "M", "L", "XL");
        Extra("DG-1026", "پیراهن کتان آستین کوتاه", "cotton-shirt", "پیراهن کتان آستین کوتاه با برش صاف.", ProductCategory.Clothing, 1_350_000, null, "#d9c7a6", false, 32, "S", "M", "L", "XL");
        Extra("DG-1027", "شلوار کتان بژ", "chino-beige", "کتان بژ با فاق راحت و پای راسته.", ProductCategory.Pants, 1_780_000, null, "#c2ad8d", true, 26, "30", "32", "34", "36");
        Extra("DG-1028", "شلوار فاق بلند مشکی", "tailored-black", "شلوار پارچه‌ای مشکی با خط اتو.", ProductCategory.Pants, 2_250_000, 2_600_000, "#111111", false, 18, "31", "32", "33", "34");
        Extra("DG-1029", "جین اسلیم ذغالی", "slim-jeans", "جین اسلیم ذغالی با کش جزئی.", ProductCategory.Pants, 1_990_000, null, "#2c3138", false, 27, "30", "32", "34", "36");
        Extra("DG-1030", "شلوار لینن تابستانی", "linen-trouser", "لینن تابستانی خنک با کمر کشی پنهان.", ProductCategory.Pants, 1_860_000, 2_100_000, "#d8cbb8", false, 22, "31", "32", "33", "34");
        Extra("DG-1031", "اسلش نخی سرمه‌ای", "navy-jogger", "اسلش نخی سرمه‌ای برای حرکت راحت.", ProductCategory.Pants, 1_420_000, null, "#24324a", false, 34, "S", "M", "L", "XL");
        Extra("DG-1032", "کتونی چرم سفید", "court-white", "کفش کورت چرم سفید با زیره صاف.", ProductCategory.Sneakers, 3_450_000, null, "#f7f7f5", true, 16, "40", "41", "42", "43", "44");
        Extra("DG-1033", "اسنیکر جیر خاکستری", "suede-grey", "اسنیکر جیر خاکستری با بند تخت.", ProductCategory.Sneakers, 3_980_000, 4_400_000, "#9aa0a6", false, 14, "41", "42", "43", "44");
        Extra("DG-1034", "کفش رسمی چرم مشکی", "oxford-shoe", "کفش آکسفورد چرم مشکی برای مراسم.", ProductCategory.Sneakers, 4_850_000, null, "#0e0e0e", true, 12, "40", "41", "42", "43", "44");
        Extra("DG-1035", "صندل چرم تابستانی", "leather-sandal", "صندل چرم با بند قابل تنظیم.", ProductCategory.Sneakers, 1_650_000, null, "#8a5a3a", false, 20, "40", "41", "42", "43");
        Extra("DG-1036", "کتونی رانینگ مشکی", "black-runner", "رانینگ مشکی سبک با رویه تنفس‌دار.", ProductCategory.Sneakers, 3_050_000, 3_400_000, "#1b1b1b", false, 19, "40", "41", "42", "43", "44");
        Extra("DG-1037", "کت جین آبی", "denim-jacket", "کت جین آبی با دکمه‌های فلزی.", ProductCategory.Jacket, 3_200_000, null, "#35557a", true, 15, "M", "L", "XL");
        Extra("DG-1038", "بلیزر سرمه‌ای", "navy-blazer", "بلیزر سرمه‌ای دو دکمه با آستر سبک.", ProductCategory.Jacket, 5_400_000, 6_200_000, "#1c2740", true, 9, "48", "50", "52", "54");
        Extra("DG-1039", "کاپشن پفی مشکی", "puffer-black", "کاپشن پفی سبک و گرم.", ProductCategory.Jacket, 4_150_000, null, "#222222", false, 14, "M", "L", "XL");
        Extra("DG-1040", "ژاکت چرم قهوه‌ای", "leather-jacket", "ژاکت چرم طبیعی با یقه ایستاده.", ProductCategory.Jacket, 8_900_000, 9_800_000, "#5a3a28", true, 6, "M", "L", "XL");
        Extra("DG-1041", "عینک آفتابی مشکی", "black-shades", "عینک آفتابی مشکی با فرم مستطیل.", ProductCategory.Glasses, 1_180_000, null, "#111111", false, 30, "Free");
        Extra("DG-1042", "عینک فلزی نقره‌ای", "metal-frame", "فریم فلزی نازک با دسته سبک.", ProductCategory.Glasses, 1_340_000, 1_520_000, "#c5c8cc", false, 22, "Free");
        Extra("DG-1043", "ساعت چرمی مشکی", "leather-watch", "ساعت با بند چرم مشکی و قاب باریک.", ProductCategory.Watch, 4_600_000, null, "#1a1a1a", true, 10, "Free");
        Extra("DG-1044", "ساعت مینیمال سفید", "white-watch", "ساعت صفحه سفید با بند استیل.", ProductCategory.Watch, 3_950_000, 4_500_000, "#f2f2f2", false, 11, "Free");
        Extra("DG-1045", "کلاه باکت کرم", "bucket-hat", "کلاه باکت کتان کرم برای آفتاب.", ProductCategory.Hat, 540_000, null, "#e7dcc8", false, 38, "Free");
        Extra("DG-1046", "کلاه بافت زمستانی", "beanie-wool", "کلاه بافت پشمی با لبه تا‌شونده.", ProductCategory.Hat, 480_000, null, "#2f343a", false, 42, "Free");
        Extra("DG-1047", "کمربند مشکی سگک ساده", "black-belt", "کمربند چرم مشکی با سگک براق.", ProductCategory.Belt, 760_000, null, "#111111", false, 33, "85", "90", "95", "100");
        Extra("DG-1048", "دستبند استیل", "steel-bracelet", "دستبند استیل با قفل مگنتی.", ProductCategory.Accessories, 920_000, null, "#b9bdc2", false, 27, "Free");
        Extra("DG-1049", "کیف پول چرم", "leather-wallet", "کیف پول چرم دوقلو با جای کارت.", ProductCategory.Accessories, 1_150_000, 1_350_000, "#6a432c", true, 24, "Free");
        Extra("DG-1050", "کراوات بافت سرمه‌ای", "knit-tie", "کراوات بافت سرمه‌ای با گره آماده.", ProductCategory.Accessories, 640_000, null, "#243044", false, 18, "Free");
        Extra("DG-1051", "جوراب ساق‌بلند مشکی", "long-socks", "جوراب ساق‌بلند نخی جعبه‌ای.", ProductCategory.Socks, 280_000, null, "#1c1c1c", false, 70, "Free");
        Extra("DG-1052", "جوراب مچی سفید", "ankle-socks", "سه جفت جوراب مچی سفید.", ProductCategory.Socks, 260_000, null, "#f5f5f5", false, 75, "Free");

        return list;
    }
}
