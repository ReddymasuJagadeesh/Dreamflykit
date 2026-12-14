namespace Dreamflykit.Contracts.Common;

public sealed record ApiOperationResponse(bool Success, string Message);

public sealed record ApiOperationResponse<T>(bool Success, string Message, T? Data = default);
