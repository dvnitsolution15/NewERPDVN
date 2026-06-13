namespace DVN.EOS.SharedKernel.Application;

public interface IDateTimeService
{
    DateTimeOffset UtcNow { get; }
    DateOnly Today { get; }
}
