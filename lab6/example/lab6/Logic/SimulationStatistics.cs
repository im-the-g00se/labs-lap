namespace Lab6.Logic;

internal sealed record SimulationStatistics(int CreatedOrders, int CompletedOrders, int CancelledOrders,
    TimeSpan TotalCompletionTime, int MaximumQueueLength)
{
    public TimeSpan? AverageCompletionTime =>
        CompletedOrders == 0 ? null : TotalCompletionTime / CompletedOrders;
}
