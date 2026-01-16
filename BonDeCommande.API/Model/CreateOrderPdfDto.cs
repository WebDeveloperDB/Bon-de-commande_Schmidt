namespace BonDeCommande.API.Model
{
    public class CreateOrderPdfDto
    {
        public string Site { get; set; } = string.Empty;
        public string Workstation { get; set; } = string.Empty;
        public string PreparationPost { get; set; } = string.Empty;
        public string? Comment { get; set; }

        public List<CreateOrderLineDto> Lines { get; set; } = new();
    }

    public class CreateOrderLineDto
    {
        public Guid ArticleId { get; set; }
        public string Reference { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
    }
}
