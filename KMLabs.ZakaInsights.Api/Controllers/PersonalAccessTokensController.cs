using System.Security.Claims;
using AutoMapper;
using KMLabs.ZakaInsights.Api.Auth;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers;

/// <summary>
/// Manages personal access tokens for the signed-in account.
/// </summary>
[ApiController]
[Route("api/personal-access-tokens")]
public sealed class PersonalAccessTokensController : ControllerBase
{
    private readonly IPersonalAccessTokenService _service;
    private readonly IMapper _mapper;

    /// <summary>
    /// Creates a controller for personal access token management.
    /// </summary>
    /// <param name="service">The token lifecycle service.</param>
    /// <param name="mapper">The object mapper.</param>
    public PersonalAccessTokensController(
        IPersonalAccessTokenService service,
        IMapper mapper)
    {
        _service = service;
        _mapper = mapper;
    }

    /// <summary>
    /// Gets personal access tokens owned by the signed-in account.
    /// </summary>
    /// <param name="ct">Stops the request when the client disconnects.</param>
    /// <returns>Token metadata without token secrets.</returns>
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.SessionOnly)]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var tokens = await _service.GetAllAsync(UserId, ct);
        var result = ApiResponse<IReadOnlyList<PersonalAccessToken>>.SuccessResponse(
            "Personal access tokens retrieved successfully.",
            tokens);

        return Ok(result);
    }

    /// <summary>
    /// Gets one personal access token without exposing its secret.
    /// </summary>
    /// <param name="id">The token identifier.</param>
    /// <param name="ct">Stops the request when the client disconnects.</param>
    /// <returns>The requested token metadata.</returns>
    [HttpGet("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.SessionOnly)]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        try
        {
            var token = await _service.GetAsync(UserId, id, ct);
            var result = ApiResponse<PersonalAccessToken>.SuccessResponse(
                "Personal access token retrieved successfully.",
                token);

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            var result = ApiResponse<object>.ErrorResponse(ex.Message);
            return BadRequest(result);
        }
    }

    /// <summary>
    /// Issues a personal access token whose secret is returned once.
    /// </summary>
    /// <param name="request">The token name, granular budget permissions, and optional expiry.</param>
    /// <param name="ct">Stops issuance when the client disconnects.</param>
    /// <returns>The token metadata and one-time secret.</returns>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.SessionOnly)]
    public async Task<IActionResult> Create(
        CreatePersonalAccessTokenRequest request,
        CancellationToken ct)
    {
        try
        {
            var token = await _service.CreateAsync(UserId, request, ct);
            var result = ApiResponse<IssuedPersonalAccessToken>.SuccessResponse(
                "Personal access token created successfully.",
                token);

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            var result = ApiResponse<object>.ErrorResponse(ex.Message);
            return BadRequest(result);
        }
    }

    /// <summary>
    /// Revokes the current secret and generates a replacement secret.
    /// </summary>
    /// <param name="id">The token identifier.</param>
    /// <param name="ct">Stops rotation when the client disconnects.</param>
    /// <returns>The existing token metadata and one-time replacement secret.</returns>
    [HttpPost("{id:int}/revoke")]
    [Authorize(Policy = AuthorizationPolicies.SessionOnly)]
    public async Task<IActionResult> Revoke(int id, CancellationToken ct)
    {
        try
        {
            var token = await _service.RotateAsync(UserId, id, ct);
            var result = ApiResponse<IssuedPersonalAccessToken>.SuccessResponse(
                "The previous token was revoked and a new token was generated.",
                token);

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            var result = ApiResponse<object>.ErrorResponse(ex.Message);
            return BadRequest(result);
        }
    }

    /// <summary>
    /// Permanently deletes a personal access token.
    /// </summary>
    /// <param name="id">The token identifier.</param>
    /// <param name="ct">Stops deletion when the client disconnects.</param>
    /// <returns>A confirmation that the token was removed.</returns>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.SessionOnly)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        try
        {
            await _service.DeleteAsync(UserId, id, ct);
            var result = ApiResponse<object>.SuccessResponse(
                "Personal access token deleted successfully.");

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            var result = ApiResponse<object>.ErrorResponse(ex.Message);
            return BadRequest(result);
        }
    }

    /// <summary>
    /// Validates a user-supplied personal access token for a trusted third party.
    /// </summary>
    /// <param name="request">The complete personal access token supplied by the user.</param>
    /// <param name="ct">Stops validation when the caller disconnects.</param>
    /// <returns>The token validity, owning account, and exact granular permissions.</returns>
    [HttpPost("validate")]
    [Authorize(Policy = AuthorizationPolicies.IntegrationApiKey)]
    public async Task<IActionResult> Validate(
        ValidatePersonalAccessTokenRequest request,
        CancellationToken ct)
    {
        try
        {
            var validationResult = await _service.ValidateRequirementsAsync(
                request.Token,
                request.RequiredPermissions,
                ct);
            var validation = _mapper.Map<PersonalAccessTokenValidation>(validationResult);
            var result = ApiResponse<PersonalAccessTokenValidation>.SuccessResponse(
                "Personal access token validation completed.",
                validation);

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            var result = ApiResponse<object>.ErrorResponse(ex.Message);
            return BadRequest(result);
        }
    }

    private string UserId
    {
        get
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException("A signed-in user is required.");
            }

            return userId;
        }
    }
}
