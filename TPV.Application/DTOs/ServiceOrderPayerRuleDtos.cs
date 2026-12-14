namespace TPV.Application.DTOs
{
    public record SaveServiceOrderPayerRuleDto(
        string WorkPayer,
        bool WorkAddsToCustomerTotal,
        string PartPayer,
        bool PartAddsToCustomerTotal);

    public sealed record ServiceOrderPayerRuleDto(
        string ServiceType,
        string WorkPayer,
        bool WorkAddsToCustomerTotal,
        string PartPayer,
        bool PartAddsToCustomerTotal)
        : SaveServiceOrderPayerRuleDto(WorkPayer, WorkAddsToCustomerTotal, PartPayer, PartAddsToCustomerTotal);
}
