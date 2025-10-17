using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
public class RemoveCoOwnerCommand
{
    public Guid? AssetId { get; set; }
    public AssetType AssetType { get; set; }
    public Guid CoOwnerId { get; set; }
}
