using Microsoft.AspNetCore.Mvc;
using OPAOWebService.Server.Factories.Interfaces;
using OPAOWebService.Server.Infrastructure.Security.Interfaces;
using OPAOWebService.Server.Models.DTOs.Requests;
using OPAOWebService.Server.Models.DTOs.Responses;
using OPAOWebService.Server.Models.Entities;
using System.Diagnostics;

namespace OPAOWebService.Server.Business.Interfaces
{
    /// <summary>
    /// Defines the contract for user authentication, authorization, and credential management operations.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 28-MAY-2026</para>
    /// <para><strong>Version:</strong> 1.0.0</para>
    /// <para><strong>File:</strong> IAuthService.cs</para>
    /// </remarks>
    public interface IAuthService
    {
        //Task<UserDto> Login(LoginRequest request);
        Task<(UserDto? User, string? Token)> Login(LoginRequest request);

        Task<string?> Authenticate(AuthenticateRequest request);

        /// <summary>
        /// Asynchronously resets a user's password utilizing security key validations and encryption protection handlers.
        /// </summary>
        /// <param name="request">The reset payload containing user identification and updated security information.</param>
        /// <param name="configProtector">The infrastructure protection service used to handle secure configurations.</param>
        /// <returns>A task representing the operation, wrapping an <see cref="ActionResult{T}"/> with a <see cref="GenericResponse"/>.</returns>

        Task<GenericResponse> ResetPasswordAsync(ResetPasswordRequest request);
    }
}
