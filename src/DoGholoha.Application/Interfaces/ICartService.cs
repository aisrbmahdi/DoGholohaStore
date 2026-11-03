using DoGholoha.Application.DTOs;

namespace DoGholoha.Application.Interfaces;

public interface ICartService
{
    CartDto GetCart();
    Task<CartDto> AddAsync(AddToCartRequest request, CancellationToken ct = default);
    CartDto UpdateQuantity(Guid productId, Guid? variantId, int quantity);
    CartDto Remove(Guid productId, Guid? variantId);
    void Clear();
}
