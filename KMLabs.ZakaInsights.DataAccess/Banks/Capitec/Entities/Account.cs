namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities
{
    public class Account
    {
        public int Id { get; set; }
        public string AccountNumber { get; set; } = null!;

        public string Name { get; set; } = null!;

        public string UserId { get; set; } = null!;

        public bool IsSavingsAccount { get; set; }

        public string? SavingsName { get; set; }

        public decimal? UtilizationTargetPercent { get; set; }

        public int AccountTypeId { get; set; }
        public AccountType AccountType { get; set; } = null!;

        public ICollection<Statement> Statements { get; set; } = new List<Statement>();
    }
}
