namespace ArtsakhApp.Application.People.Models.Commands.Shared;
public class PersonSpecificExtraInfo
{
    public bool? IsWillingToReturnToHomeland { get; set; }
    public string? ReturnToHomelandComment { get; set; }
    public bool? NeedsFinancialAssistance { get; set; }
    public string? FinancialAssistanceNeedComment { get; set; }
    public bool? IsWillingToProvideFinancialAssistance { get; set; }
    public string? FinancialAssistanceOfferComment { get; set; }
    public bool? HasPropertyInArtsakh { get; set; }
}
