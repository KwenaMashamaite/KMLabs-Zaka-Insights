using AutoMapper;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DTOs.Auth;
using KMLabs.ZakaInsights.Application.Models.Auth;
using PersonalAccessTokenDto = KMLabs.ZakaInsights.DTOs.Auth.PersonalAccessToken;
using PersonalAccessTokenEntity = KMLabs.ZakaInsights.DataAccess.Auth.Entities.PersonalAccessToken;
using PersonalAccessTokenValidationDto = KMLabs.ZakaInsights.DTOs.Auth.PersonalAccessTokenValidation;

namespace KMLabs.ZakaInsights.Application.Mapping;

/// <summary>
/// Defines mappings for authentication and personal access token models.
/// </summary>
public sealed class AuthMappingProfile : Profile
{
    /// <summary>
    /// Creates authentication mappings.
    /// </summary>
    public AuthMappingProfile()
    {
        CreateMap<AuthUser, AuthProfile>();
        CreateMap<PersonalAccessTokenEntity, PersonalAccessTokenDto>();
        CreateMap<PersonalAccessTokenEntity, ValidatedPersonalAccessToken>();
        CreateMap<PersonalAccessTokenValidationResult, PersonalAccessTokenValidationDto>();
    }
}
