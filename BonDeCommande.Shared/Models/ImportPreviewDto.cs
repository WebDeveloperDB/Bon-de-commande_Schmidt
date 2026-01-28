using System;
using System.Collections.Generic;

namespace BonDeCommande.Shared.Models
{
    public class ImportPreviewDto
    {
        public List<ArticleImportChangeDto> Changes { get; set; } = new();
        public int NewArticlesCount { get; set; }
        public int UpdatedArticlesCount { get; set; }
        public int WarningsCount { get; set; }
    }

    public class ArticleImportChangeDto
    {
        public string Reference { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        public ImportChangeType ChangeType { get; set; }
        public List<FieldChangeDto> FieldChanges { get; set; } = new();
    }

    public enum ImportChangeType
    {
        New,
        Update,
        NoChange,
        Error
    }

    public class FieldChangeDto
    {
        public string FieldName { get; set; } = string.Empty;
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
    }
}
