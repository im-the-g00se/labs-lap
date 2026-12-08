namespace Lab6.Logic;

internal sealed record Settings
{
    public required int OrderCount { get; init; }
    public required int GenerationIntervalMs { get; init; }
    public required int GenerationJitterMs { get; init; }
    public required int CallDurationMs { get; init; }
    public required int CallJitterMs { get; init; }
    public required int MissChancePercent { get; init; }
    public required int MissDurationMs { get; init; }

    public void Validate()
    {
        if (OrderCount < 10)
            throw new ArgumentException("OrderCount: требуется не менее 10 заказов.");
        if (MissChancePercent is < 0 or > 100)
            throw new ArgumentException("MissChancePercent: вероятность должна быть от 0 до 100%.");
        if (MissDurationMs < 0)
            throw new ArgumentException("MissDurationMs: время недозвона не может быть отрицательным.");

        ValidateDelay(GenerationIntervalMs, GenerationJitterMs, nameof(GenerationIntervalMs), nameof(GenerationJitterMs));
        ValidateDelay(CallDurationMs, CallJitterMs, nameof(CallDurationMs), nameof(CallJitterMs));
    }

    private static void ValidateDelay(int duration, int jitter, string durationName, string jitterName)
    {
        if (duration < 0 || jitter < 0 || duration > int.MaxValue - jitter)
            throw new ArgumentException($"{durationName} и {jitterName}: значения должны быть неотрицательными, сумма — не больше {int.MaxValue} мс.");
    }
}
