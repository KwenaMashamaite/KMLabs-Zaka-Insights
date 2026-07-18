using AutoMapper;
using KMLabs.ZakaInsights.DataAccess.Salary.Enums;
using KMLabs.ZakaInsights.DTOs.Salary;
using PaySlipEntity = KMLabs.ZakaInsights.DataAccess.Salary.Entities.PaySlip;
using PaySlipItemEntity = KMLabs.ZakaInsights.DataAccess.Salary.Entities.PaySlipItem;

namespace KMLabs.ZakaInsights.Application.Mapping
{
    /// <summary>
    /// Provides salary mapping configuration.
    /// </summary>
    public sealed class SalaryMappingProfile : Profile
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SalaryMappingProfile"/> class.
        /// </summary>
        public SalaryMappingProfile()
        {
            CreateMap<PaySlipItemEntity, PaySlipItem>()
                .ForCtorParam(nameof(PaySlipItem.Id), options => options.MapFrom(source => source.Id))
                .ForCtorParam(nameof(PaySlipItem.Name), options => options.MapFrom(source => source.Name))
                .ForCtorParam(nameof(PaySlipItem.Description), options => options.MapFrom(source => source.Description))
                .ForCtorParam(nameof(PaySlipItem.Amount), options => options.MapFrom(source => source.Amount));

            CreateMap<PaySlipEntity, PaySlip>()
                .ForCtorParam(nameof(PaySlip.Id), options => options.MapFrom(source => source.Id))
                .ForCtorParam(nameof(PaySlip.Provider), options => options.MapFrom(source => source.Provider))
                .ForCtorParam(nameof(PaySlip.SalaryMonth), options => options.MapFrom(source => source.SalaryMonth))
                .ForCtorParam(nameof(PaySlip.CostToCompany), options => options.MapFrom(source => source.CostToCompany))
                .ForCtorParam(nameof(PaySlip.GrossPay), options => options.MapFrom(source => source.GrossPay))
                .ForCtorParam(nameof(PaySlip.TotalDeductions), options => options.MapFrom(source => source.TotalDeductions))
                .ForCtorParam(nameof(PaySlip.NettPay), options => options.MapFrom(source => source.NettPay))
                .ForCtorParam(nameof(PaySlip.UploadedAtUtc), options => options.MapFrom(source => source.UploadedAtUtc))
                .ForCtorParam(nameof(PaySlip.DocumentId), options => options.MapFrom(source => source.DocumentId))
                .ForCtorParam(nameof(PaySlip.CostToCompanyItems), options => options.MapFrom(source => GetItems(source, PaySlipItemType.CostToCompany)))
                .ForCtorParam(nameof(PaySlip.Earnings), options => options.MapFrom(source => GetItems(source, PaySlipItemType.Earnings)))
                .ForCtorParam(nameof(PaySlip.Deductions), options => options.MapFrom(source => GetItems(source, PaySlipItemType.Deductions)));
        }

        private static IReadOnlyList<PaySlipItemEntity> GetItems(PaySlipEntity source, PaySlipItemType type)
        {
            return source.Items
                .Where(item => item.PaySlipItemTypeId == type)
                .OrderBy(item => item.Id)
                .ToList();
        }
    }
}
