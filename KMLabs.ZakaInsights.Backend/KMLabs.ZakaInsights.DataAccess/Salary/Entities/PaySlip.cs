using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Salary.Entities
{
    /// <summary>
    /// Represents an imported payslip for a user and pay month.
    /// </summary>
    public sealed class PaySlip
    {
        /// <summary>
        /// Gets or sets the payslip identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the user that owns the payslip.
        /// </summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the payslip provider.
        /// </summary>
        public string Provider { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the salary month.
        /// </summary>
        public DateTime SalaryMonth { get; set; }

        /// <summary>
        /// Gets or sets the cost to company amount.
        /// </summary>
        [Encrypted]
        public decimal CostToCompany { get; set; }

        /// <summary>
        /// Gets or sets the gross pay amount.
        /// </summary>
        [Encrypted]
        public decimal GrossPay { get; set; }

        /// <summary>
        /// Gets or sets the total deductions amount.
        /// </summary>
        [Encrypted]
        public decimal TotalDeductions { get; set; }

        /// <summary>
        /// Gets or sets the nett pay amount.
        /// </summary>
        [Encrypted]
        public decimal NettPay { get; set; }

        /// <summary>
        /// Gets or sets the date and time when the payslip was imported.
        /// </summary>
        public DateTime UploadedAtUtc { get; set; }

        /// <summary>
        /// Gets or sets the stored document identifier, when the source document is retained.
        /// </summary>
        public int? DocumentId { get; set; }

        /// <summary>
        /// Gets or sets the payslip line items.
        /// </summary>
        public ICollection<PaySlipItem> Items { get; set; } = new List<PaySlipItem>();
    }
}
