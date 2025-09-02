using ArtsakhApp.Application._Common.Interfaces;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application._Common.Services;
public class CodeGenerator : ICodeGenerator
{
    private readonly IApplicationDbContext _context;

    public CodeGenerator(IApplicationDbContext context)
    {
        _context = context;
    }
    public async Task<string> GenerateNextCodeAsync<TEntity>()
        where TEntity : class
    {
        var lastCode = await _context.Set<TEntity>()
            .OrderByDescending(x => EF.Property<DateTime>(x, "Created")) 
            .Select(x => EF.Property<string>(x, "Code"))
            .FirstOrDefaultAsync();

        int nextNumber = 1;

        if (!string.IsNullOrEmpty(lastCode) && int.TryParse(lastCode, out var parsed))
        {
            nextNumber = parsed + 1;
        }

        return nextNumber < 100000
            ? nextNumber.ToString("D5") // 00001…99999
            : nextNumber.ToString();    // 100000+ no padding
    }
}

