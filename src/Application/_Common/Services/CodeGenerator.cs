using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application._Common.Services;
public class CodeGenerator : ICodeGenerator
{
    private const int MaxAttempts = 5;
    private readonly IApplicationDbContext _context;

    private readonly Dictionary<Type, string> _prefixes = new()
    {
        { typeof(Building), "B" },
        { typeof(Land), "L" },
        { typeof(MovableProperty), "MP" },
        { typeof(LegalPerson), "LP" }
    };

    public CodeGenerator(IApplicationDbContext context)
    {
        _context = context;
    }
    public async Task<string> GenerateNextCodeAsync<TEntity>()
        where TEntity : class
    {
        var entityType = typeof(TEntity);

        if (!_prefixes.TryGetValue(entityType, out var prefix))
            throw new InvalidOperationException($"No code prefix defined for {entityType.Name}");

        var lastCode = await _context.Set<TEntity>()
            .OrderByDescending(x => EF.Property<DateTime>(x, "Created")) 
            .Select(x => EF.Property<string>(x, "Code"))
            .FirstOrDefaultAsync();

        int nextNumber = 1;

        if (!string.IsNullOrEmpty(lastCode))
        {
            var parts = lastCode.Split('-');
            if (parts.Length == 2 && int.TryParse(parts[1], out var parsed))
            {
                nextNumber = parsed + 1;
            }
        }

        // Format: PREFIX-00001
        return $"{prefix}-{nextNumber:D5}";
    }

    public async Task<string> GenerateUniqueSocialCardAsync(CancellationToken cancellationToken)
    {
        int attempts = 0;
        string socialCard;

        do
        {
            if (attempts++ >= MaxAttempts)
            {
                throw new InvalidOperationException("Failed to generate a unique SocialCard after multiple attempts.");
            }

            socialCard = UniqueSocialNumberGenerator.Generate();

        } while (await _context.People.AnyAsync(p => p.SocialCard == socialCard, cancellationToken));

        return socialCard;
    }
}

