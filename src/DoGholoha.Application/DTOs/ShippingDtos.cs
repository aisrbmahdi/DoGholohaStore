using DoGholoha.Domain.Enums;

namespace DoGholoha.Application.DTOs;

public record ShippingQuoteDto(
    ShippingProvider Provider,
    string ProviderName,
    string Description,
    decimal Cost,
    int EstimatedDays);

public record ShippingCreateResult(
    bool Success,
    string? TrackingCode,
    string Status,
    string? Error);
