namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class AssignEmployeeCommand
{
    public Guid ConversationId { get; set; }
    public string EmployeeId { get; set; }
}
