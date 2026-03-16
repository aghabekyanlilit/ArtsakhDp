using ArtsakhApp.Application._Common.Constants;
using FluentValidation;
using Microsoft.AspNetCore.Http;

namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class UpdateGroupConversationCommandValidator : AbstractValidator<UpdateGroupConversationCommand>
{
    private readonly string[] _allowedFormats = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long _maxFileSize = 5 * 1024 * 1024; // 5 MB

    public UpdateGroupConversationCommandValidator()
    {
        RuleFor(x => x.ConversationId)
            .NotEmpty().WithMessage(ValidationMessage.Required);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(ValidationMessage.Required)
            .Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(ValidationMessage.CannotBeWhitespace)
            .MaximumLength(100).WithMessage(ValidationMessage.MaxLength100);

        RuleFor(x => x.GroupPhoto)
            .Must(BeAValidFormat).WithMessage(ValidationMessage.InvalidFileFormat)
            .Must(BeAValidSize).WithMessage(ValidationMessage.ExceededFileSize);
    }

    private bool BeAValidFormat(IFormFile? file)
    {
        if (file == null) return true;

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        return _allowedFormats.Contains(extension);
    }

    private bool BeAValidSize(IFormFile? file)
    {
        if (file == null) return true;

        return file.Length <= _maxFileSize;
    }
}
