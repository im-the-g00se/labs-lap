namespace Lab6.Logic;

internal sealed class SimulationSettings
{
    public required int OrderCount { get; init; }
    public required int GenerationIntervalMilliseconds { get; init; }
    public required int MaxGenerationRandomDelayMilliseconds { get; init; }
    public required int ProcessingMilliseconds { get; init; }
    public required int MaxProcessingRandomDelayMilliseconds { get; init; }
    public int ExtraProcessingChancePercent { get; init; }
    public int DamageChancePercent { get; init; }
    public int ExtraProcessingMilliseconds { get; init; }

    public void Validate()
    {
        if (OrderCount < 10)
        {
            throw new InvalidDataException("OrderCount должен быть не меньше 10.");
        }

        ValidateDelay(
            GenerationIntervalMilliseconds,
            MaxGenerationRandomDelayMilliseconds,
            "генерация");
        ValidateDelay(
            ProcessingMilliseconds,
            MaxProcessingRandomDelayMilliseconds,
            "обработка");

        if (ExtraProcessingChancePercent is < 0 or > 100 || DamageChancePercent is < 0 or > 100)
        {
            throw new InvalidDataException("Шансы форс-мажоров должны быть от 0 до 100 процентов.");
        }

        if (ExtraProcessingChancePercent + DamageChancePercent > 100)
        {
            throw new InvalidDataException("Сумма шансов форс-мажоров не должна превышать 100 процентов.");
        }

        if (ExtraProcessingMilliseconds < 0)
        {
            throw new InvalidDataException("ExtraProcessingMilliseconds должен быть неотрицательным.");
        }
    }

    private static void ValidateDelay(int baseMilliseconds, int maxRandomDelayMilliseconds, string phase)
    {
        if (baseMilliseconds < 0 || maxRandomDelayMilliseconds < 0)
        {
            throw new InvalidDataException($"Задержки для этапа «{phase}» должны быть неотрицательными.");
        }

        if (maxRandomDelayMilliseconds > int.MaxValue - baseMilliseconds)
        {
            throw new InvalidDataException($"Сумма задержек для этапа «{phase}» превышает допустимое значение.");
        }
    }
}
