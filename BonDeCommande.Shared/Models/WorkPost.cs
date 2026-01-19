using System;
using System.Collections.Generic;

namespace BonDeCommande.Shared.Models;

public partial class WorkPost
{
    public int Id { get; set; }
    
    public string Name { get; set; } = null!;
    
    public int SiteId { get; set; }
    
    public string SiteName { get; set; } = string.Empty;
    
    public string SiteCode { get; set; } = string.Empty;
    
    public string? Type { get; set; }
    
    public bool IsActive { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime? UpdatedAt { get; set; }
}
