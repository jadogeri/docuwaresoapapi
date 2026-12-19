using System.Collections.Generic;
using System.Text.Json.Serialization;
using OPAOWebService.Server.DTO.Requests;
using OPAOWebService.Server.DTO.Responses;
using OPAOWebService.Server.Models.Entities;

namespace OPAOWebService.Server.Infrastructure.Serialization
{
    /// <summary>
    /// System.Text.Json compile-time source generation context for high-throughput, low-allocation serialization.
    /// </summary>
    [JsonSourceGenerationOptions(
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false)]
    [JsonSerializable(typeof(GenericResponse))]
    [JsonSerializable(typeof(UserDto))]
    [JsonSerializable(typeof(List<UserDto>))]
    [JsonSerializable(typeof(RoleDto))]
    [JsonSerializable(typeof(List<RoleDto>))]
    [JsonSerializable(typeof(AuthResponse))]
    [JsonSerializable(typeof(AuthenticateTokenResponse))]
    [JsonSerializable(typeof(LogEntryDto))]
    [JsonSerializable(typeof(List<LogEntryDto>))]
    [JsonSerializable(typeof(AuditLogEntry))]
    [JsonSerializable(typeof(List<AuditLogEntry>))]
    [JsonSerializable(typeof(SystemStatusDto))]
    [JsonSerializable(typeof(CamaResTransactionRequest))]
    [JsonSerializable(typeof(CamaResTransactionResponse))]
    public partial class OpaoJsonSerializerContext : JsonSerializerContext
    {
    }
}
