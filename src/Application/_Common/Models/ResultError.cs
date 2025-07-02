namespace ArtsakhApp.Application._Common.Models;
public class ResultError
{
    public string Code { get; set; } = default!;
    public string? Message { get; set; }
    public IDictionary<string, object>? Metadata { get; set; }

    public ResultError(string code, string? message = null, IDictionary<string, object>? metadata = null)
    {
        Code = code;
        Message = message;
        Metadata = metadata;
    }
}
