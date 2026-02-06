using System;
using System.Linq;
using System.IO;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using BonDeCommande.Shared.Models;

namespace BonDeCommande.API.Pdf
{
    public class BonDeCommandeDocument
    {
        private readonly CartPdfDto _data;
        private readonly DateTime _generationDate;
        private Document _document;

        public BonDeCommandeDocument(CartPdfDto data)
        {
            _data = data;

            if (_data.Lines != null)
            {
                _data.Lines = _data.Lines
                    .OrderBy(l => l.Location ?? "")
                    .ThenBy(l => l.Designation ?? "")
                    .ToList();
            }

            _generationDate = data.CreatedAt ?? DateTime.Now;
        }

        public byte[] GeneratePdf()
        {
            _document = new Document();
            _document.Info.Title = "Bon de Commande";

            DefineStyles();
            CreatePage();

            var renderer = new PdfDocumentRenderer(true);
            renderer.Document = _document;
            renderer.RenderDocument();

            using (var stream = new MemoryStream())
            {
                renderer.PdfDocument.Save(stream);
                return stream.ToArray();
            }
        }

        private void DefineStyles()
        {
            // Get the default style
            Style style = _document.Styles["Normal"];
            // Use a font that is more likely to be available or mapped correctly
            style.Font.Name = "Verdana";
            style.Font.Size = 10;

            style = _document.Styles.AddStyle("Heading1", "Normal");
            style.Font.Size = 24;
            style.Font.Bold = true;
            style.Font.Italic = true;
            style.ParagraphFormat.Alignment = ParagraphAlignment.Center;

            style = _document.Styles.AddStyle("SmallInfo", "Normal");
            style.Font.Size = 8;

            style = _document.Styles.AddStyle("TableHeader", "Normal");
            style.Font.Bold = true;
            style.ParagraphFormat.Alignment = ParagraphAlignment.Center;
        }

        private void CreatePage()
        {
            Section section = _document.AddSection();
            section.PageSetup.TopMargin = "1.5cm";
            section.PageSetup.BottomMargin = "1.5cm";
            section.PageSetup.LeftMargin = "1.5cm";
            section.PageSetup.RightMargin = "1.5cm";

            CreateHeader(section);
            CreateContent(section);
            CreateFooter(section);
        }

        private void CreateHeader(Section section)
        {
            var header = section.Headers.Primary;

            // Small top text
            header.AddParagraph("F.BAILLY - modèle du 01/09/10").Style = "SmallInfo";

            // Title
            var titlePara = header.AddParagraph("BON DE COMMANDE");
            titlePara.Style = "Heading1";
            titlePara.Format.SpaceBefore = "0.5cm";
            titlePara.Format.SpaceAfter = "0.5cm";

            // Info Table (2 columns)
            var infoTable = header.AddTable();
            infoTable.Borders.Visible = false;
            infoTable.AddColumn("11cm");
            infoTable.AddColumn("5cm");

            var row = infoTable.AddRow();

            // Left Column: Details
            var leftText = row.Cells[0].AddParagraph();
            AddLabelValue(leftText, "Service: ", _data.Site);
            leftText = row.Cells[0].AddParagraph();
            AddLabelValue(leftText, "UET: ", "");
            leftText = row.Cells[0].AddParagraph();
            AddLabelValue(leftText, "Poste de travail: ", _data.Workstation);
            leftText = row.Cells[0].AddParagraph();
            AddLabelValue(leftText, "Demandeur: ", _data.RequestedBy);

            var destValue = (_data.ProductionPosts != null && _data.ProductionPosts.Any())
                ? string.Join(", ", _data.ProductionPosts)
                : _data.PreparationPost;
            leftText = row.Cells[0].AddParagraph();
            leftText.Format.SpaceBefore = "0.2cm";
            AddLabelValue(leftText, "Dest.: ", destValue);

            // Right Column: Dates
            var rightCell = row.Cells[1];
            rightCell.Format.Alignment = ParagraphAlignment.Center;

            rightCell.AddParagraph("Date de recommande");
            var datePara = rightCell.AddParagraph($"{_generationDate:dd/MM/yyyy} {_generationDate:HH:mm:ss}");

            datePara.Format.Font.Bold = true;
            datePara.Format.Borders.Width = 1.5;
            datePara.Format.Borders.DistanceFromTop = "2pt";
            datePara.Format.Borders.DistanceFromBottom = "2pt";
            datePara.Format.Borders.DistanceFromLeft = "2pt";
            datePara.Format.Borders.DistanceFromRight = "2pt";

            rightCell.AddParagraph("Date de livraison").Format.SpaceBefore = "0.2cm";
            var emptyBox = rightCell.AddParagraph(" "); // Add space to ensure height
            emptyBox.Format.Borders.Width = 1.5;
            emptyBox.Format.LineSpacing = "25pt";
            emptyBox.Format.LineSpacingRule = LineSpacingRule.Exactly;
        }

        private void AddLabelValue(Paragraph p, string label, string value)
        {
            var f = p.AddFormattedText(label);
            f.Bold = true;
            f.Underline = Underline.Single;
            p.AddText(value ?? "");
        }

        private void CreateContent(Section section)
        {
            var table = section.AddTable();
            table.Borders.Width = 0.5;
            table.Format.SpaceBefore = "0.5cm";

            // Columns matching QuestPDF definition (60, Rel, 60, 80, 60, 60)
            // Total width on A4 is ~17-18cm. 
            table.AddColumn("2cm");    // N° Art
            table.AddColumn("6cm");    // Désignation
            table.AddColumn("1.5cm");  // Unité
            table.AddColumn("3cm");    // Lieu de stockage
            table.AddColumn("2cm");    // Qté cdée
            table.AddColumn("2cm");    // Qté livrée

            // Header Row
            var headerRow = table.AddRow();
            headerRow.HeadingFormat = true;
            headerRow.Format.Alignment = ParagraphAlignment.Center;
            headerRow.Format.Font.Bold = true;
            headerRow.Shading.Color = Color.Parse("#FCE5CD");
            headerRow.Borders.Width = 1.5;

            headerRow.Cells[0].AddParagraph("N° Art.");
            headerRow.Cells[1].AddParagraph("Désignation");
            headerRow.Cells[2].AddParagraph("Unité");
            headerRow.Cells[3].AddParagraph("Lieu de\nstockage");
            headerRow.Cells[4].AddParagraph("Qté cdée");
            headerRow.Cells[5].AddParagraph("Qté livrée");

            foreach (var line in _data.Lines)
            {
                var row = table.AddRow();
                row.VerticalAlignment = VerticalAlignment.Center;

                row.Cells[0].AddParagraph(line.Reference ?? "").Format.Alignment = ParagraphAlignment.Center;
                row.Cells[1].AddParagraph(line.Designation ?? "").Format.Alignment = ParagraphAlignment.Left;
                row.Cells[2].AddParagraph(line.Unit ?? "").Format.Alignment = ParagraphAlignment.Center;
                row.Cells[3].AddParagraph(line.Location ?? "").Format.Alignment = ParagraphAlignment.Center;
                row.Cells[4].AddParagraph(line.Quantity.ToString("0.##")).Format.Alignment = ParagraphAlignment.Center;
                row.Cells[5].AddParagraph("");
            }

            if (!string.IsNullOrWhiteSpace(_data.Comment))
            {
                var commentPara = section.AddParagraph($"Commentaire : {_data.Comment}");
                commentPara.Format.Font.Italic = true;
                commentPara.Format.SpaceBefore = "0.4cm";
            }
        }

        private void CreateFooter(Section section)
        {
            var footer = section.Footers.Primary;

            var table = footer.AddTable();
            table.Borders.Visible = false;
            table.AddColumn("8cm");
            table.AddColumn("8cm");

            var row = table.AddRow();
            row.Cells[0].AddParagraph(_generationDate.ToString("dd/MM/yyyy")).Format.Alignment = ParagraphAlignment.Left;

            var p = row.Cells[1].AddParagraph();
            p.Format.Alignment = ParagraphAlignment.Right;
            p.AddText("Page ");
            p.AddPageField();
            p.AddText("/");
            p.AddNumPagesField();
        }
    }
}
