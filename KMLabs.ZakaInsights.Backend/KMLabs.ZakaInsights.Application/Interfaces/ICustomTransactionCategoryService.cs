using KMLabs.ZakaInsights.DTOs.Categorization;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Manages user-defined transaction categories shared across financial providers.
    /// </summary>
    public interface ICustomTransactionCategoryService
    {
        /// <summary>Reads the signed-in user's assignment-rule IDs for an owned custom category without changing them.</summary>
        /// <param name="id">The exact owned custom category ID.</param>
        /// <param name="ct">Cancels the query.</param>
        /// <returns>The sorted assignment-rule IDs for the category.</returns>
        Task<IReadOnlyList<int>> GetAssignmentRuleIdsAsync(int id, CancellationToken ct = default);

        /// <summary>Gets the current user's custom transaction categories.</summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The custom transaction categories ordered by name.</returns>
        Task<IReadOnlyList<CustomTransactionCategory>> GetCategoriesAsync(CancellationToken ct = default);

        /// <summary>Gets a custom transaction category owned by the current user.</summary>
        /// <param name="id">The category identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The requested custom transaction category.</returns>
        Task<CustomTransactionCategory> GetCategoryAsync(int id, CancellationToken ct = default);

        /// <summary>Finds a custom transaction category by name.</summary>
        /// <param name="name">The category name.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching category, or <see langword="null"/>.</returns>
        Task<CustomTransactionCategory?> FindCategoryAsync(string name, CancellationToken ct = default);

        /// <summary>Creates a custom transaction category.</summary>
        /// <param name="request">The category details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The created category.</returns>
        Task<CustomTransactionCategory> CreateCategoryAsync(
            SaveCustomTransactionCategoryRequest request,
            CancellationToken ct = default);

        /// <summary>Renames a custom transaction category.</summary>
        /// <param name="id">The category identifier.</param>
        /// <param name="request">The revised category details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated category.</returns>
        Task<CustomTransactionCategory> UpdateCategoryAsync(
            int id,
            SaveCustomTransactionCategoryRequest request,
            CancellationToken ct = default);

        /// <summary>Deletes a custom transaction category.</summary>
        /// <param name="id">The category identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteCategoryAsync(int id, CancellationToken ct = default);
    }
}
