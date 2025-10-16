using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain._Common.Interfaces;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Interfaces;
public interface IVerificationManager
{
    Task<Result> ChangeStatusAsync<TEntity>(
        ChangeVerificationStatusCommand request,
        InformationType infoType,
        VerificationEntityType verificationType,
        CancellationToken cancellationToken)
        where TEntity : class, IVerifiableEntity;
}

