namespace ArtsakhApp.Domain.Enums;
public enum HistoryEventType
{
    None,
    Create,
    Attach,
    Update,  
    Delete,
    PhoneChange,                 
    EmailChange,
    PasswordChange,       
    PasswordForgotReset,  
    PasswordAdminReset,     
    Submitted,
    Process,
    Review,
    Approve,
    Reject,
    Deactivate,
    Reactivate
}
