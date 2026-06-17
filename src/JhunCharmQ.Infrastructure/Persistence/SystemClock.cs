using JhunCharmQ.Application.Common.Interfaces;

namespace JhunCharmQ.Infrastructure.Persistence;

public class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
