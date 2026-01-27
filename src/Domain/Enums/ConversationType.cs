namespace ArtsakhApp.Domain.Enums;

public enum ConversationType
{
    None = 0,
    Direct,   // 1-to-1
    Support,  // user ↔ employees
    Internal  // employee ↔ admin
}
