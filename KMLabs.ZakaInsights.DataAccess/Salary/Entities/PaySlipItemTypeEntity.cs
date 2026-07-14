using KMLabs.ZakaInsights.DataAccess.Salary.Enums;

namespace KMLabs.ZakaInsights.DataAccess.Salary.Entities
{
    /// <summary>
    /// Represents a payslip line item type.
    /// </summary>
    public sealed class PaySlipItemTypeEntity
    {
        /// <summary>
        /// Gets or sets the payslip line item type identifier.
        /// </summary>
        public PaySlipItemType Id { get; set; }

        /// <summary>
        /// Gets or sets the payslip line item type name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the payslip line item type description.
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the payslip line items assigned to the type.
        /// </summary>
        public ICollection<PaySlipItem> Items { get; set; } = new List<PaySlipItem>();
    }
}
