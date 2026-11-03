namespace DoGholoha.Application.DTOs;

public record PaymentStartResult(bool Success, string? PaymentUrl, string? Authority, string? Error);

public record PaymentVerifyResult(bool Success, string? RefId, string? Message);
