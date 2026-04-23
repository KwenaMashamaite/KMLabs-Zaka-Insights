namespace KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities
{
    public class AccountType
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;

        public ICollection<Account> Accounts { get; set; } = new List<Account>();
    }
}
