namespace ArtsakhApp.Application.PersonMerge.Models.Commands;
public class MergePeopleCommand
{
    public Guid FirstPersonId { get; set; }
    public Guid SecondPersonId { get; set; }
}
