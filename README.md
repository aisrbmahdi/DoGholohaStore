# دو قلوها — فروشگاه سه‌بعدی پوشاک

فروشگاه آنلاین با تجربه ورود به مغازه (Three.js)، معماری Clean، Razor Pages و SQL Server.

## ساختار

```
src/
  DoGholoha.Domain          موجودیت‌ها و اینترفیس‌ها
  DoGholoha.Application     سرویس‌ها و DTO
  DoGholoha.Infrastructure  EF Core، زرین‌پال، اسنپ، تیپاکس
  DoGholoha.Web             Razor Pages + صحنه سه‌بعدی
```

## پیش‌نیاز

- .NET 9 SDK
- SQL Server روی سرور محلی `DESKTOP-TLRIS12`

## اجرا

```bash
cd DoGholoha.Store
dotnet run --project src/DoGholoha.Web
```

آدرس پیش‌فرض: [http://localhost:5071](http://localhost:5071)

### اتصال دیتابیس

```json
"Database": { "Provider": "SqlServer" },
"ConnectionStrings": {
  "DefaultConnection": "Server=DESKTOP-TLRIS12;Database=DoGholohaStore;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
}
```

## امکانات

- مغازه سه‌بعدی با حرکت WASD و انتخاب محصول
- کاتالوگ: لباس، شلوار، جوراب، عینک، کتونی، کت، اکسسوری و …
- سبد خرید مبتنی بر Session
- تسویه حساب + پرداخت آزمایشی زرین‌پال
- ارسال پس از پرداخت با **اسنپ** یا **تیپاکس** (حالت sandbox)

## تنظیمات

- `ConnectionStrings:DefaultConnection` — دیتابیس SQL Server
- `Zarinpal:UseSandbox` — `true` برای درگاه آزمایشی
- `Zarinpal:MerchantId` — برای اتصال واقعی
