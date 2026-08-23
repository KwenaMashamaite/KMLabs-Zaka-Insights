using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Renders Razor components to HTML.
    /// </summary>
    public interface IRazorComponentRenderer
    {
        /// <summary>
        /// Renders a Razor component with the supplied parameters.
        /// </summary>
        /// <typeparam name="TComponent">The Razor component to render.</typeparam>
        /// <param name="parameters">The component parameters.</param>
        /// <returns>The rendered HTML.</returns>
        Task<string> RenderAsync<TComponent>(IDictionary<string, object?> parameters)
            where TComponent : IComponent;
    }
}
