using InventoryManagement.DTOs.AttributeDefinitions;
using InventoryManagement.Services.AttributeDefinitions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.Controllers
{
    [Authorize]
    [Route("api/attribute-definitions")]
    [ApiController]
    public class AttributeDefinitionsController : ControllerBase
    {
        private readonly IAttributeDefinitionService _attributeDefinitionService;

        public AttributeDefinitionsController(IAttributeDefinitionService attributeDefinitionService)
        {
            _attributeDefinitionService = attributeDefinitionService;
        }

        [HttpPost]
        public async Task<ActionResult<AttributeDefinitionDto>> CreateAttributeDefinition(AttributeDefinitionDto dto)
        {
            var definition = await _attributeDefinitionService.CreateAttributeDefinition(dto, User);
            return CreatedAtAction(
                nameof(GetAttributeDefinition),
                new { id = definition.Id },
                definition);
        }

        [HttpGet("store/{storeId}")]
        public async Task<ActionResult<IEnumerable<AttributeDefinitionDto>>> GetAttributeDefinitionsByStore(Guid storeId)
        {
            var definitions = await _attributeDefinitionService.GetAttributeDefinitionsByStore(storeId, User);
            return Ok(definitions);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<AttributeDefinitionDto>> GetAttributeDefinition(Guid id)
        {
            var definition = await _attributeDefinitionService.GetAttributeDefinitionById(id, User);
            return Ok(definition);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<AttributeDefinitionDto>> UpdateAttributeDefinition(Guid id, AttributeDefinitionDto dto)
        {
            var definition = await _attributeDefinitionService.UpdateAttributeDefinition(id, dto, User);
            return Ok(definition);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAttributeDefinition(Guid id)
        {
            await _attributeDefinitionService.DeleteAttributeDefinition(id, User);
            return NoContent();
        }
    }
}
