namespace ArtsakhApp.Application._Common.Exceptions;

public class NotFoundException: Exception
{
    public NotFoundException(string entityName) : base($"{entityName} was not found.")
    {
    }
    public NotFoundException(string name, object key)
        : base($"Entity \"{name}\" ({key}) was not found.")
    {
    }
}
