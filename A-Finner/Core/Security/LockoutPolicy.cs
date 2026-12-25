namespace A_Finner.Core.Security;

public static class LockoutPolicy
{
    public const int FreeAttempts = 5;

    /// <summary>30s after the 5th failure, doubling each time, capped at one hour.</summary>
    public static TimeSpan DelayAfter(int failures) => failures < FreeAttempts
        ? TimeSpan.Zero
        : TimeSpan.FromSeconds(Math.Min(3600, 30L << Math.Min(failures - FreeAttempts, 10)));
}
