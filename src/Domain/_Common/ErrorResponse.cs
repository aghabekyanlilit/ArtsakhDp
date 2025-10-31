namespace ArtsakhApp.Domain._Common;

public class ErrorResponse
{
    public ErrorResponse(int statusCode, string? message = null, Dictionary<string, string[]>? errors = null)
    {
        StatusCode = statusCode;
        Message = message;
        Errors = errors;
    }

    public int StatusCode { get; set; }
    public string? Message { get; set; }
    public Dictionary<string, string[]>? Errors { get; }
}
