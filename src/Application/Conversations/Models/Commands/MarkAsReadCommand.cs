using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ArtsakhApp.Application.Conversations.Models.Commands;

public class MarkAsReadCommand
{
    public Guid ConversationId { get; set; }
    public string UserId { get; set; }
}
