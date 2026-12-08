namespace Lab6.Logic;

internal enum EventKind { Created, Queued, Started, Missed, Returned, Confirmed, Failed, GenerationFinished }

internal readonly record struct SimulationEvent(
    EventKind Kind, int OrderId = 0, int OperatorId = 0, int Attempt = 0, int QueueLength = 0);
