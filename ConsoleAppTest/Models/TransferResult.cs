namespace ConsoleAppTest.Models;

/// <summary>Expected business failures (insufficient funds, bad input) are results, not exceptions.</summary>
public sealed class TransferResult
{
    public bool Success { get; }
    public string? FailureReason { get; }

    private TransferResult(bool success, string? failureReason)
    {
        Success = success;
        FailureReason = failureReason;
    }

    public static TransferResult Ok() => new(true, null);
    public static TransferResult Fail(string reason) => new(false, reason);

    public override string ToString() => Success ? "Success" : $"Failed: {FailureReason}";
}
