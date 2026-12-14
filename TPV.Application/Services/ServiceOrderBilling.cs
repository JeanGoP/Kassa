namespace TPV.Application.Services
{
    public static class ServiceOrderBilling
    {
        private static readonly string[] ServiceTypes = { "PREVENTIVO", "CORRECTIVO", "REVISION_PLAN", "GARANTIA", "RETRABAJO", "ALISTAMIENTO" };
        private static readonly string[] Payers = { "CLIENTE", "FABRICA", "INTERNO" };

        internal static string NormalizeServiceType(string? value) => NormalizeOption(value, ServiceTypes, "tipo de servicio");

        internal static (string Payer, bool AddsToCustomerTotal) Resolve(string? payer, bool addsToCustomerTotal)
        {
            var normalized = NormalizeOption(payer, Payers, "pagador");
            return (normalized, IsCustomerBillable(normalized, addsToCustomerTotal));
        }

        public static bool IsCustomerBillable(string? payer, bool addsToCustomerTotal) =>
            addsToCustomerTotal && payer?.Trim().ToUpperInvariant() is not ("FABRICA" or "FÁBRICA" or "INTERNO");

        private static string NormalizeOption(string? value, string[] options, string fieldName)
        {
            var normalized = value?.Trim().ToUpperInvariant();
            if (normalized == null || !options.Contains(normalized))
                throw new InvalidOperationException($"El {fieldName} no pertenece a la lista permitida.");
            return normalized;
        }
    }
}
