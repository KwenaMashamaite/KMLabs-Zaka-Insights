using KMLabs.ZakaInsights.DataAccess.Salary.Enums;
using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Salary.Entities
{
    /// <summary>
    /// Represents a payslip line item.
    /// </summary>
    public sealed class PaySlipItem
    {
        /// <summary>
        /// Gets or sets the payslip line item identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the parent payslip identifier.
        /// </summary>
        public int PaySlipId { get; set; }

        /// <summary>
        /// Gets or sets the parent payslip.
        /// </summary>
        public PaySlip PaySlip { get; set; } = null!;

        /// <summary>
        /// Gets or sets the payslip line item type identifier.
        /// </summary>
        public PaySlipItemType PaySlipItemTypeId { get; set; }

        /// <summary>
        /// Gets or sets the payslip line item type.
        /// </summary>
        public PaySlipItemTypeEntity PaySlipItemType { get; set; } = null!;

        /// <summary>
        /// Gets or sets the line item name.
        /// </summary>
        [Encrypted]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the line item description.
        /// </summary>
        [Encrypted]
        public string? Description { get; set; }

        /// <summary>
        /// Gets or sets the line item amount.
        /// </summary>
        [Encrypted]
        public decimal Amount { get; set; }
    }
}
