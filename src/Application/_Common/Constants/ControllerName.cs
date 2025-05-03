namespace ArtsakhBankLoans.Application._Common.Constants;

public static class ControllerName
{
    public static readonly List<string> CustomerController  = new()
    {
        "ValidateIdentity",
        "InvalidateIdentity"
    };
    public static readonly List<string> LoanController  = new()
    {
        "ApproveLoan",
        "RejectLoan",
    };
}

