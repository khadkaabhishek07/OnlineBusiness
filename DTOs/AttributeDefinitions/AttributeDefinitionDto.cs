namespace InventoryManagement.DTOs.AttributeDefinitions
{
    public class AttributeDefinitionDto
    {
        public Guid Id { get; set; }
        public Guid StoreId { get; set; }
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public bool IsRequired { get; set; }
        public string DataType { get; set; }
        public List<string> PossibleValues { get; set; } = new List<string>();
    }
}
