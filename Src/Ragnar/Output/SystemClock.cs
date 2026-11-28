namespace Ragnar.Output;

/// <summary>Gets the current local date and time.</summary>
/// <returns>A local DateTime representing the current moment.</returns>
/// <example><![CDATA[DateTime t = clock.UtcNow;]]></example>
public record SystemClock : IClock
{
    /// <summary>Gets the current local date and time.</summary>
    /// <returns>A local DateTime representing the current moment.</returns>
    public DateTime Now => DateTime.Now;

    /// <summary>Gets the current UTC date and time.</summary>
    /// <returns>A UTC DateTime representing the current moment.</returns>
    public DateTime UtcNow => DateTime.UtcNow;
}
