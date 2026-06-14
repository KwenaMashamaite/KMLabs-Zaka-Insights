namespace KMLabs.ZakaInsights.Web.Shared.Charts
{
    public static class ZakaApexChartOptions
    {
        private const string CurrencyTooltipFormatter = """
            function(value) {
                if (value === null || value === undefined || isNaN(value)) {
                    return value;
                }

                return 'R' + Number(value).toLocaleString('en-ZA', {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 2
                });
            }
            """;

        private const string PieDataLabelFormatter = """
            function(value, options) {
                const label = options.w.config.labels[options.seriesIndex];
                const amount = options.w.config.series[options.seriesIndex];
                return label + ': R' + Number(amount).toLocaleString('en-ZA', {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 2
                });
            }
            """;

        private const string PieLegendFormatter = """
            function(seriesName, options) {
                const amount = options.w.globals.series[options.seriesIndex];
                return seriesName + ' - R' + Number(amount).toLocaleString('en-ZA', {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 2
                });
            }
            """;

        public static ApexCharts.ApexChartOptions<TItem> Currency<TItem>()
            where TItem : class
        {
            return new ApexCharts.ApexChartOptions<TItem>
            {
                Tooltip = new ApexCharts.Tooltip
                {
                    Y = new ApexCharts.TooltipY
                    {
                        Formatter = CurrencyTooltipFormatter
                    }
                }
            };
        }

        public static ApexCharts.ApexChartOptions<TItem> CurrencyPie<TItem>(bool useLegend)
            where TItem : class
        {
            var options = Currency<TItem>();
            options.DataLabels = new ApexCharts.DataLabels
            {
                Enabled = !useLegend,
                Formatter = PieDataLabelFormatter,
                Style = new ApexCharts.DataLabelsStyle
                {
                    FontSize = "12px",
                    FontWeight = "700"
                },
                Background = new ApexCharts.DataLabelsBackground
                {
                    Enabled = true,
                    BorderRadius = 4,
                    Opacity = 0.92,
                    Padding = 4
                }
            };
            options.Legend = new ApexCharts.Legend
            {
                Show = useLegend,
                Position = ApexCharts.LegendPosition.Right,
                Formatter = PieLegendFormatter,
                Labels = new ApexCharts.LegendLabels
                {
                    UseSeriesColors = false
                }
            };
            options.PlotOptions = new ApexCharts.PlotOptions
            {
                Pie = new ApexCharts.PlotOptionsPie
                {
                    DataLabels = new ApexCharts.PieDataLabels
                    {
                        MinAngleToShowLabel = useLegend ? 360 : 8
                    }
                }
            };

            return options;
        }
    }
}
