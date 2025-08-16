namespace ArtsakhApp.Application._Common.Helpers;
public static class ValidationErrorFormatter
{
    public static object Format(FluentValidation.Results.ValidationResult validationResult)
    {
        var errors = validationResult.Errors
            .GroupBy(e => Char.ToLowerInvariant(e.PropertyName[0]) + e.PropertyName.Substring(1))
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).ToList()
            );

        return new
        {
            code = "VALIDATION_ERROR",
            message = (string?)null,
            errors
        };
    }
}
