namespace BonDeCommande.Shared.Models
{
    public class CartPdfDto
    {
        public string Site { get; set; } = "";
        public string Workstation { get; set; } = "";
        public string RequestedBy { get; set; } = "";
        public string PreparationPost { get; set; } = "";
        public string? Comment { get; set; }
        public DateTime? CreatedAt { get; set; }
        public List<string> ProductionPosts { get; set; } = new();
        public List<CartLinePdfDto> Lines { get; set; } = new();
    }

    public class CartLinePdfDto
    {
        public int ArticleId { get; set; }
        public string Reference { get; set; } = "";
        public string Designation { get; set; } = "";
        public string Unit { get; set; } = "";
        public string Location { get; set; } = "";
        public decimal Quantity { get; set; }
    }
}
