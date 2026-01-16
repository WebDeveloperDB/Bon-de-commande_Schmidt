using System;
using System.Collections.Generic;

namespace BonDeCommande.Shared.Models;

public partial class User
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string Email { get; set; } = null!;

    public int RoleId { get; set; }

    public virtual Role? Role { get; set; }

    public int? WorkPostId { get; set; }

    public virtual WorkPost? WorkPost { get; set; }

    public int? SiteId { get; set; }

    public virtual Site? Site { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
