using System.Text.Json;
using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Interfaces;

namespace DoGholoha.Web.Services;

public class SessionCartService(IHttpContextAccessor httpContextAccessor, IUnitOfWork uow) : ICartService
{
    private const string Key = "dogholoha_cart";
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private ISession Session => httpContextAccessor.HttpContext?.Session
        ?? throw new InvalidOperationException("Session در دسترس نیست.");

    public CartDto GetCart()
    {
        var items = Load();
        return ToDto(items);
    }

    public async Task<CartDto> AddAsync(AddToCartRequest request, CancellationToken ct = default)
    {
        var product = await uow.Products.GetByIdAsync(request.ProductId, ct)
            ?? throw new InvalidOperationException("محصول یافت نشد.");

        string? size = null, color = null;
        var price = product.Price;
        if (request.VariantId is Guid vid)
        {
            var variant = await uow.ProductVariants.GetByIdAsync(vid, ct);
            if (variant is not null)
            {
                size = variant.Size;
                color = variant.Color;
                price = variant.PriceOverride ?? product.Price;
            }
        }

        var items = Load();
        var existing = items.FirstOrDefault(i => i.ProductId == request.ProductId && i.VariantId == request.VariantId);
        if (existing is not null)
            existing.Quantity += Math.Max(1, request.Quantity);
        else
        {
            items.Add(new CartLine
            {
                ProductId = product.Id,
                VariantId = request.VariantId,
                Name = product.Name,
                Size = size,
                Color = color,
                ImageUrl = product.ImageUrl,
                ColorHex = product.ColorHex,
                UnitPrice = price,
                Quantity = Math.Max(1, request.Quantity),
                Code = product.Code
            });
        }

        Save(items);
        return ToDto(items);
    }

    public CartDto UpdateQuantity(Guid productId, Guid? variantId, int quantity)
    {
        var items = Load();
        var item = items.FirstOrDefault(i => i.ProductId == productId && i.VariantId == variantId);
        if (item is null) return ToDto(items);
        if (quantity <= 0) items.Remove(item);
        else item.Quantity = quantity;
        Save(items);
        return ToDto(items);
    }

    public CartDto Remove(Guid productId, Guid? variantId)
    {
        var items = Load();
        items.RemoveAll(i => i.ProductId == productId && i.VariantId == variantId);
        Save(items);
        return ToDto(items);
    }

    public void Clear()
    {
        Session.Remove(Key);
    }

    private List<CartLine> Load()
    {
        var json = Session.GetString(Key);
        if (string.IsNullOrEmpty(json)) return [];
        return JsonSerializer.Deserialize<List<CartLine>>(json, JsonOptions) ?? [];
    }

    private void Save(List<CartLine> items) =>
        Session.SetString(Key, JsonSerializer.Serialize(items, JsonOptions));

    private static CartDto ToDto(List<CartLine> items)
    {
        var dtoItems = items.Select(i => new CartItemDto(
            i.ProductId, i.VariantId, i.Name, i.Size, i.Color, i.ImageUrl, i.ColorHex,
            i.UnitPrice, i.Quantity, i.UnitPrice * i.Quantity, i.Code ?? "")).ToList();
        return new CartDto(dtoItems, dtoItems.Sum(i => i.LineTotal), dtoItems.Sum(i => i.Quantity));
    }

    private sealed class CartLine
    {
        public Guid ProductId { get; set; }
        public Guid? VariantId { get; set; }
        public string Name { get; set; } = "";
        public string? Size { get; set; }
        public string? Color { get; set; }
        public string ImageUrl { get; set; } = "";
        public string ColorHex { get; set; } = "#000";
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public string Code { get; set; } = "";
    }
}
