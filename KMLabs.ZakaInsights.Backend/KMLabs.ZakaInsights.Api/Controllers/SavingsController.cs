using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Savings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Provides operations for savings accounts, goals, and targets.
    /// </summary>
    [ApiController]
    [Route("api/savings")]
    [Authorize]
    public sealed class SavingsController : ControllerBase
    {
        private readonly ISavingsService _savingsService;

        /// <summary>
        /// Creates a new savings controller.
        /// </summary>
        /// <param name="savingsService">The service that manages savings accounts, goals, and targets.</param>
        public SavingsController(ISavingsService savingsService)
        {
            _savingsService = savingsService;
        }

        /// <summary>
        /// Gets savings accounts.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's savings bank accounts.</returns>
        [HttpGet("accounts")]
        public async Task<IActionResult> GetAccounts(CancellationToken ct)
        {
            var accounts = await _savingsService.GetSavingsAccountsAsync(ct);
            var result = ApiResponse<IReadOnlyList<SavingsAccountInfo>>.SuccessResponse(
                "Savings accounts retrieved successfully.",
                accounts);

            return Ok(result);
        }

        /// <summary>
        /// Gets contributions made to savings accounts.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's imported savings contribution transactions.</returns>
        [HttpGet("contributions")]
        public async Task<IActionResult> GetContributions(CancellationToken ct)
        {
            var contributions = await _savingsService.GetContributionsAsync(ct);
            var result = ApiResponse<IReadOnlyList<SavingsContribution>>.SuccessResponse(
                "Savings contributions retrieved successfully.",
                contributions);

            return Ok(result);
        }

        /// <summary>
        /// Gets savings goals.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's savings goals.</returns>
        [HttpGet("goals")]
        public async Task<IActionResult> GetGoals(CancellationToken ct)
        {
            var goals = await _savingsService.GetGoalsAsync(ct);
            var result = ApiResponse<IReadOnlyList<SavingsGoal>>.SuccessResponse(
                "Savings goals retrieved successfully.",
                goals);

            return Ok(result);
        }

        /// <summary>
        /// Creates a savings goal.
        /// </summary>
        /// <param name="request">The savings goal details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The created savings goal.</returns>
        [HttpPost("goals")]
        public async Task<IActionResult> CreateGoal([FromBody] CreateSavingsGoalRequest request, CancellationToken ct)
        {
            try
            {
                var goal = await _savingsService.CreateGoalAsync(request, ct);
                var result = ApiResponse<SavingsGoal>.SuccessResponse("Savings goal created successfully.", goal);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Updates an in-progress savings goal.
        /// </summary>
        /// <param name="id">The savings goal identifier.</param>
        /// <param name="request">The updated savings goal details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated savings goal.</returns>
        [HttpPut("goals/{id:int}")]
        public async Task<IActionResult> UpdateGoal(
            int id,
            [FromBody] UpdateSavingsGoalRequest request,
            CancellationToken ct)
        {
            try
            {
                var goal = await _savingsService.UpdateGoalAsync(id, request, ct);
                var result = ApiResponse<SavingsGoal>.SuccessResponse("Savings goal updated successfully.", goal);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Gets savings targets.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The user's savings targets.</returns>
        [HttpGet("targets")]
        public async Task<IActionResult> GetTargets(CancellationToken ct)
        {
            var targets = await _savingsService.GetTargetsAsync(ct);
            var result = ApiResponse<IReadOnlyList<SavingsTarget>>.SuccessResponse(
                "Savings targets retrieved successfully.",
                targets);

            return Ok(result);
        }

        /// <summary>
        /// Creates a savings target under the active goal.
        /// </summary>
        /// <param name="request">The savings target details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The created savings target.</returns>
        [HttpPost("targets")]
        public async Task<IActionResult> CreateTarget([FromBody] CreateSavingsTargetRequest request, CancellationToken ct)
        {
            try
            {
                var target = await _savingsService.CreateTargetAsync(request, ct);
                var result = ApiResponse<SavingsTarget>.SuccessResponse("Savings target created successfully.", target);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Updates a savings target.
        /// </summary>
        /// <param name="id">The savings target identifier.</param>
        /// <param name="request">The savings target details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated savings target.</returns>
        [HttpPut("targets/{id:int}")]
        public async Task<IActionResult> UpdateTarget(
            int id,
            [FromBody] UpdateSavingsTargetRequest request,
            CancellationToken ct)
        {
            try
            {
                var target = await _savingsService.UpdateTargetAsync(id, request, ct);
                var result = ApiResponse<SavingsTarget>.SuccessResponse("Savings target updated successfully.", target);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Deletes a savings target.
        /// </summary>
        /// <param name="id">The savings target identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A success response when the target has been deleted.</returns>
        [HttpDelete("targets/{id:int}")]
        public async Task<IActionResult> DeleteTarget(int id, CancellationToken ct)
        {
            try
            {
                await _savingsService.DeleteTargetAsync(id, ct);
                var result = ApiResponse<object>.SuccessResponse("Savings target deleted successfully.");

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Commits available savings movement to goal targets.
        /// </summary>
        /// <param name="id">The savings goal identifier.</param>
        /// <param name="request">The allocation details.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated savings goal.</returns>
        [HttpPost("goals/{id:int}/allocation-commits")]
        public async Task<IActionResult> CommitAllocation(
            int id,
            [FromBody] CommitSavingsAllocationRequest request,
            CancellationToken ct)
        {
            try
            {
                var goal = await _savingsService.CommitAllocationAsync(id, request, ct);
                var result = ApiResponse<SavingsGoal>.SuccessResponse("Savings allocation committed successfully.", goal);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }

        /// <summary>
        /// Closes a savings goal that has already been met.
        /// </summary>
        /// <param name="id">The savings goal identifier.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The closed savings goal.</returns>
        [HttpPost("goals/{id:int}/close")]
        public async Task<IActionResult> CloseGoal(int id, CancellationToken ct)
        {
            try
            {
                var goal = await _savingsService.CloseGoalAsync(id, ct);
                var result = ApiResponse<SavingsGoal>.SuccessResponse("Savings goal closed successfully.", goal);

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                var result = ApiResponse<object>.ErrorResponse(ex.Message);
                return BadRequest(result);
            }
        }
    }
}
