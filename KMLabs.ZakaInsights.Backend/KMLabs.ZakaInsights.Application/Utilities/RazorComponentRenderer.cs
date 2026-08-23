using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace KMLabs.ZakaInsights.Application.Utilities
{
    /// <inheritdoc />
    public sealed class RazorComponentRenderer : IRazorComponentRenderer
    {
        private readonly HtmlRenderer _htmlRenderer;

        public RazorComponentRenderer(HtmlRenderer htmlRenderer)
        {
            _htmlRenderer = htmlRenderer;
        }

        /// <inheritdoc />
        public Task<string> RenderAsync<TComponent>(IDictionary<string, object?> parameters)
            where TComponent : IComponent
        {
            var parameterView = ParameterView.FromDictionary(parameters);

            return _htmlRenderer.Dispatcher.InvokeAsync(async () =>
            {
                var output = await _htmlRenderer.RenderComponentAsync<TComponent>(parameterView);
                return output.ToHtmlString();
            });
        }
    }
}
