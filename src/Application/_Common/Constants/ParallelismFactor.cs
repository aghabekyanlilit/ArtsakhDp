namespace ArtsakhBankLoans.Application._Common.Constants;

public static class ParallelismSettings
{
    /// <summary>
    /// The total number of available processor threads.
    /// </summary>
    public static readonly int TotalThreads = Environment.ProcessorCount;

    /// <summary>
    /// Low parallelism level (~25% of available threads), suitable for lightweight tasks.
    /// </summary>
    public static readonly int LowParallelism = Math.Max(1, (int)Math.Round(TotalThreads * 0.25));

    /// <summary>
    /// Medium parallelism level (~50% of available threads), a balance between performance and system load.
    /// </summary>
    public static readonly int MediumParallelism = Math.Max(1, (int)Math.Round(TotalThreads * 0.5));

    /// <summary>
    /// Optimal parallelism level (~70% of available threads), suitable for most use cases.
    /// </summary>
    public static readonly int OptimalParallelism = Math.Max(1, (int)Math.Round(TotalThreads * 0.7));

    /// <summary>
    /// Maximum parallelism level (100% of available threads), used for resource-intensive operations.
    /// </summary>
    public static readonly int MaxParallelism = TotalThreads;
}
