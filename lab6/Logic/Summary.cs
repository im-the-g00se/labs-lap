namespace Lab6.Logic;

internal sealed record Summary(int Created, int Confirmed, int Failed, int MaxQueue, TimeSpan Total, TimeSpan Elapsed)
{
    public TimeSpan Average => Confirmed == 0 ? TimeSpan.Zero : Total / Confirmed;
}
