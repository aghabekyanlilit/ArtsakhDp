namespace ArtsakhApp.Application._Common.Models;

public class PasswordOptionsResponse
{
    public int MinLength { get; set; }
    public int MaxLength { get; set; }
    public int MonthsBeforeReset { get; set; }
}
