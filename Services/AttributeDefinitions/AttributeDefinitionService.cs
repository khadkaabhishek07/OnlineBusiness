using AutoMapper;
using InventoryManagement.Data;
using InventoryManagement.DTOs.AttributeDefinitions;
using InventoryManagement.Services.Stores;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace InventoryManagement.Services.AttributeDefinitions
{
    // AttributeDefinitionService.cs
    public class AttributeDefinitionService : IAttributeDefinitionService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly IStoreService _storeService;
        private readonly JsonSerializerOptions _jsonOptions;

        public AttributeDefinitionService(
            ApplicationDbContext context,
            IMapper mapper,
            IStoreService storeService)
        {
            _context = context;
            _mapper = mapper;
            _storeService = storeService;

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            };
        }

        public async Task<AttributeDefinitionDto> CreateAttributeDefinition(AttributeDefinitionDto dto, ClaimsPrincipal user)
        {
            await _storeService.GetStoreById(dto.StoreId, user);

            var definition = new AttributeDefinition
            {
                StoreId = dto.StoreId,
                Name = dto.Name,
                DisplayName = dto.DisplayName,
                IsRequired = dto.IsRequired,
                DataType = dto.DataType,
                PossibleValues = JsonSerializer.Serialize(dto.PossibleValues, _jsonOptions)
            };

            _context.AttributeDefinitions.Add(definition);
            await _context.SaveChangesAsync();

            return await GetAttributeDefinitionById(definition.Id, user);
        }

        // public async Task<IEnumerable<AttributeDefinitionDto>> GetAttributeDefinitionsByStore(Guid storeId, ClaimsPrincipal user)
        // {
        //     await _storeService.GetStoreById(storeId, user);
        //
        //     var definitions = await _context.AttributeDefinitions
        //         .Where(ad => ad.StoreId == storeId)
        //         .ToListAsync();
        //
        //     return definitions.Select(d => ConvertToDto(d));
        // }
        
        public async Task<IEnumerable<AttributeDefinitionDto>> GetAttributeDefinitionsByStore(Guid storeId, ClaimsPrincipal user)
        {
            await _storeService.GetStoreById(storeId, user);

            var definitions = await _context.AttributeDefinitions
                .Where(ad => ad.StoreId == storeId)
                .ToListAsync();

            var dtos = definitions.Select(d => ConvertToDto(d));

            // Ensure "Color" or "Colors" come first
            var ordered = dtos
                .OrderByDescending(d => d.DisplayName.Equals("Color", StringComparison.OrdinalIgnoreCase) 
                                        || d.DisplayName.Equals("Colors", StringComparison.OrdinalIgnoreCase)
                                        || d.DisplayName.Equals("Colour", StringComparison.OrdinalIgnoreCase)
                                        || d.DisplayName.Equals("Colours", StringComparison.OrdinalIgnoreCase))
                .ThenBy(d => d.DisplayName);

            return ordered;
        }


        public async Task<AttributeDefinitionDto> GetAttributeDefinitionById(Guid id, ClaimsPrincipal user)
        {
            var definition = await _context.AttributeDefinitions
                .Include(ad => ad.Store)
                .FirstOrDefaultAsync(ad => ad.Id == id);

            if (definition == null)
            {
                throw new KeyNotFoundException("Attribute definition not found");
            }

            await _storeService.GetStoreById(definition.StoreId, user);

            return ConvertToDto(definition);
        }

        public async Task<AttributeDefinitionDto> UpdateAttributeDefinition(Guid id, AttributeDefinitionDto dto, ClaimsPrincipal user)
        {
            var definition = await _context.AttributeDefinitions
                .FirstOrDefaultAsync(ad => ad.Id == id);

            if (definition == null)
            {
                throw new KeyNotFoundException("Attribute definition not found");
            }

            await _storeService.GetStoreById(definition.StoreId, user);

            definition.Name = dto.Name;
            definition.DisplayName = dto.DisplayName;
            definition.IsRequired = dto.IsRequired;
            definition.DataType = dto.DataType;
            definition.PossibleValues = JsonSerializer.Serialize(dto.PossibleValues, _jsonOptions);

            await _context.SaveChangesAsync();

            return await GetAttributeDefinitionById(id, user);
        }

        public async Task DeleteAttributeDefinition(Guid id, ClaimsPrincipal user)
        {
            var definition = await _context.AttributeDefinitions
                .FirstOrDefaultAsync(ad => ad.Id == id);

            if (definition == null)
            {
                throw new KeyNotFoundException("Attribute definition not found");
            }

            await _storeService.GetStoreById(definition.StoreId, user);

            _context.AttributeDefinitions.Remove(definition);
            await _context.SaveChangesAsync();
        }

        private AttributeDefinitionDto ConvertToDto(AttributeDefinition definition)
        {
            var dto = _mapper.Map<AttributeDefinitionDto>(definition);

            try
            {
                dto.PossibleValues = JsonSerializer.Deserialize<List<string>>(
                    definition.PossibleValues,
                    _jsonOptions) ?? new List<string>();
            }
            catch (JsonException)
            {
                dto.PossibleValues = new List<string>();
            }

            return dto;
        }
    }
}
