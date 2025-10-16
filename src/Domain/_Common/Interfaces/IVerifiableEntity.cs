namespace ArtsakhApp.Domain._Common.Interfaces;
public interface IVerifiableEntity
{
    Guid Id { get; }
    VerificationStatus VerificationStatus { get; set; }
}
