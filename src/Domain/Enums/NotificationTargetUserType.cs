namespace ArtsakhApp.Domain.Enums;

[Flags]
public enum NotificationTargetUserType
{
    None = 0,
    Employee = 1,
    Customer = 2,
    Both = Employee | Customer
}
