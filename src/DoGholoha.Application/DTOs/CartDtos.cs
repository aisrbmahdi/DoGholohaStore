namespace DoGholoha.Application.DTOs;

public record CartItemDto(
    Guid ProductId,
    Guid? VariantId,
    string Name,
    string? Size,
    string? Color,
    string ImageUrl,
    string ColorHex,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    string Code);

public record CartDto(IReadOnlyList<CartItemDto> Items, decimal SubTotal, int ItemCount);

public record AddToCartRequest(Guid ProductId, Guid? VariantId, int Quantity = 1);
