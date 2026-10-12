using AutoMapper;
using KMLabs.ZakaInsights.Application.Models.Loans;
using KMLabs.ZakaInsights.DTOs.Loans;

namespace KMLabs.ZakaInsights.Application.Mapping
{
    /// <summary>
    /// Defines mappings from calculated loan overview models to customer-facing contracts.
    /// </summary>
    public sealed class LoanMappingProfile : Profile
    {
        /// <summary>
        /// Creates the loan mapping configuration.
        /// </summary>
        public LoanMappingProfile()
        {
            CreateMap<LoanCategoryBreakdownMappingSource, ZInLoanCategoryBreakdown>();
            CreateMap<LoanOverviewMappingSource, ZInLoanOverview>();
        }
    }
}
