using InventoryManagement.DTOs.AttributeDefinitions;
using System.Security.Claims;

namespace InventoryManagement.Services.AttributeDefinitions
{
    public interface IAttributeDefinitionService
    {
        Task<AttributeDefinitionDto> CreateAttributeDefinition(AttributeDefinitionDto dto, ClaimsPrincipal user);
        Task<IEnumerable<AttributeDefinitionDto>> GetAttributeDefinitionsByStore(Guid storeId, ClaimsPrincipal user);
        Task<AttributeDefinitionDto> GetAttributeDefinitionById(Guid id, ClaimsPrincipal user);
        Task<AttributeDefinitionDto> UpdateAttributeDefinition(Guid id, AttributeDefinitionDto dto, ClaimsPrincipal user);
        Task DeleteAttributeDefinition(Guid id, ClaimsPrincipal user);
    }
}
