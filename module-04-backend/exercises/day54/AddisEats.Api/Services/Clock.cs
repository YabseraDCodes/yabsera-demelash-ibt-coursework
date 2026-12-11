namespace AddisEats.Api.Services;

public class Clock : IClock
{
    public DateTime GetCurrentTime()
    {
        return DateTime.UtcNow;
    }
}
