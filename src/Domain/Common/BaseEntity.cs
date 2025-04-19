using System.ComponentModel.DataAnnotations.Schema;

namespace ArtsakhApp.Domain.Common;

public abstract class BaseEntity
{
    public Guid Id { get; set; }
}
