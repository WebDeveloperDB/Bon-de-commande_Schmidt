using MiniExcelLibs.Attributes;

namespace BonDeCommande.API.Models
{
    public class WorkPostImportDto
    {
        [ExcelColumnName("Poste de charge")]
        public string PostCharge { get; set; } = string.Empty;

        [ExcelColumnName("Désignation")]
        public string Designation { get; set; } = string.Empty;

        [ExcelColumnName("Téléphone")]
        public string? Phone { get; set; }

        [ExcelColumnName("Email")]
        public string? Email { get; set; }

        [ExcelColumnName("Type de tri")]
        public string? SortType { get; set; }
        
        [ExcelColumnName("Site")]
        public string? SiteName { get; set; }
    }
}
