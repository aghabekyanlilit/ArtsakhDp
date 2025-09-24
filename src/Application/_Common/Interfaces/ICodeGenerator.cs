using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application._Common.Interfaces;
public interface ICodeGenerator
{
    Task<string> GenerateNextCodeAsync<TEntity>()
        where TEntity : class;

    Task<string> GenerateUniqueSocialCardAsync(CancellationToken cancellationToken);
}

