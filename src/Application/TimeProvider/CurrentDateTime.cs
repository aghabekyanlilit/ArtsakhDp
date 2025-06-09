namespace ArtsakhApp.Application.TimeProvider;

public class CurrentDateTime : IDateTime
{
    public DateTime Now => DateTime.UtcNow;
}
