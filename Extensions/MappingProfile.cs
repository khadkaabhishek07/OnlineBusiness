using AutoMapper;
using InventoryManagement.DTOs.Auth;
using InventoryManagement.DTOs.AttributeDefinitions;
using InventoryManagement.DTOs.Categories;
using InventoryManagement.DTOs.Dashboard;
using InventoryManagement.DTOs.Items;
using InventoryManagement.DTOs.Sales;
using InventoryManagement.DTOs.Stores;
using InventoryManagement.DTOs.Users;
using InventoryManagement.Models;
using System.Text.Json;
using InventoryManagement.DTOs.ItemImages;

namespace InventoryManagement.Extensions
{
    public class MappingProfile : Profile
    {
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        public MappingProfile()
        {
            // Auth mappings
            CreateMap<RegisterDto, User>();
            CreateMap<User, AuthResponseDto>();

            // User mappings
            CreateMap<User, UserDto>();

            // Store mappings
            CreateMap<StoreCreateDto, Store>();
            CreateMap<Store, StoreDto>();

            // Category mappings
            CreateMap<CategoryCreateDto, Category>();
            CreateMap<Category, CategoryDto>();

            // Item mappings
            CreateMap<ItemCreateDto, Item>();
            CreateMap<ItemUpdateDto, Item>();
            CreateMap<Item, ItemDto>()
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.Category.Name))
                .ForMember(dest => dest.Attributes, opt => opt.MapFrom(src =>
                    src.Attributes.ToDictionary(a => a.AttributeName, a => a.AttributeValue)));
            CreateMap<ItemImage, ItemImageDto>();

            // Sale mappings
            CreateMap<Sale, SaleResponseDto>()
                .ForMember(dest => dest.StoreName, opt => opt.MapFrom(src => src.Store.Name))
                .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => $"{src.Customer.FirstName} {src.Customer.LastName}"))
                .ForMember(dest => dest.SellerName, opt => opt.MapFrom(src => $"{src.Seller.FirstName} {src.Seller.LastName}"));

            CreateMap<SaleItem, SaleItemResponseDto>()
                .ForMember(dest => dest.ItemName, opt => opt.MapFrom(src => src.Item.Name));

            // Dashboard mappings
            CreateMap<Category, CategoryItemCountDto>()
                .ForMember(dest => dest.ItemCount, opt => opt.MapFrom(src => src.Items.Count));

            // Attribute Definition mappings
            CreateMap<AttributeDefinition, AttributeDefinitionDto>()
                .ForMember(dest => dest.PossibleValues,
                    opt => opt.MapFrom(src => JsonSerializer.Deserialize<List<string>>(src.PossibleValues ?? "[]", _jsonOptions)));

            CreateMap<AttributeDefinitionDto, AttributeDefinition>()
                .ForMember(dest => dest.PossibleValues,
                    opt => opt.MapFrom(src => JsonSerializer.Serialize(src.PossibleValues, _jsonOptions)))
                .ForMember(dest => dest.Store, opt => opt.Ignore());
        }
    }
}