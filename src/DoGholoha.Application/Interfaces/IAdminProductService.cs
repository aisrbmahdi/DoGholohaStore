using DoGholoha.Application.DTOs;
using DoGholoha.Domain.Enums;

namespace DoGholoha.Application.Interfaces;

public interface IAdminProductService
{
    Task<IReadOnlyList<AdminProductDto>> ListAsync(string? search = null, ProductCategory? category = null, bool? activeOnly = null, CancellationToken ct = default);
    Task<AdminProductDto?> GetAsync(Guid id, CancellationToken ct = default);
    Task<AdminProductDto> CreateAsync(AdminProductUpsertDto dto, CancellationToken ct = default);
    Task<AdminProductDto?> UpdateAsync(Guid id, AdminProductUpsertDto dto, CancellationToken ct = default);
    Task<bool> SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}

public interface IAdminOrderService
{
    Task<AdminDashboardDto> GetDashboardAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AdminOrderRowDto>> ListRecentAsync(int take = 50, CancellationToken ct = default);
    Task<AdminOrderDetailDto?> GetOrderAsync(Guid id, CancellationToken ct = default);
    Task<bool> UpdateStatusAsync(Guid id, OrderStatus status, string? trackingCode = null, CancellationToken ct = default);
}
