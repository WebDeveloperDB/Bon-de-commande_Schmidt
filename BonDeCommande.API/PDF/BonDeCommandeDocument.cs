using System.Linq;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using BonDeCommande.Shared.Models;
using PdfSharp.Pdf;
using Colors = MigraDoc.DocumentObjectModel.Colors;

namespace BonDeCommande.API.Pdf
{
    public class BonDeCommandeDocument
    {
        private readonly CartPdfDto _data;
        private readonly DateTime _generationDate;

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
            // Create a MigraDoc document
            Document document = CreateDocument();

            // Create a renderer for the MigraDoc document
            PdfDocumentRenderer renderer = new PdfDocumentRenderer(true);

            // Associate the MigraDoc document with a renderer
            renderer.Document = document;

            // Layout and render document to PDF
            renderer.RenderDocument();

            // Save the document...
            using (MemoryStream stream = new MemoryStream())
            {
                renderer.PdfDocument.Save(stream);
                return stream.ToArray();
            }
        }

        private Document CreateDocument()
        {
            // Create a new MigraDoc document
            Document document = new Document();
            document.Info.Title = "Bon de Commande";

            // Define styles
            DefineStyles(document);

            // Add a section to the document
            Section section = document.AddSection();

            // Page setup
            section.PageSetup.PageFormat = PageFormat.A4;
            section.PageSetup.TopMargin = "1.5cm";
            section.PageSetup.BottomMargin = "1.5cm";
            section.PageSetup.LeftMargin = "1.5cm";
            section.PageSetup.RightMargin = "1.5cm";

            // Add Header
            ComposeHeader(section);

            // Add Content (Table)
            ComposeContent(section);

            // Add Footer
            ComposeFooter(section);

            return document;
        }

        private void DefineStyles(Document document)
        {
            // Get the predefined style 'Normal'.
            Style style = document.Styles["Normal"];
            // Because all styles are derived from 'Normal', these settings apply to all styles
            // (unless overridden).
            style.Font.Name = "Arial";
            style.Font.Size = 10;

            style = document.Styles["Heading1"];
            style.Font.Size = 24;
            style.Font.Bold = true;
            style.Font.Italic = true;
            style.ParagraphFormat.Alignment = ParagraphAlignment.Center;
            style.ParagraphFormat.SpaceBefore = "0.5cm";
            style.ParagraphFormat.SpaceAfter = "0.5cm";
        }

        private void ComposeHeader(Section section)
        {
            // Top small text
            Paragraph topText = section.AddParagraph("F.BAILLY - modèle du 01/09/10");
            topText.Format.Font.Size = 8;

            // Main Title
            section.AddParagraph("BON DE COMMANDE", "Heading1");

            // Info Table (2 columns)
            Table infoTable = section.AddTable();
            infoTable.Borders.Width = 0;
            
            Column leftCol = infoTable.AddColumn("11cm");
            Column rightCol = infoTable.AddColumn("5cm");

            Row row = infoTable.AddRow();
            
            // Left Column: Details
            Paragraph p = row.Cells[0].AddParagraph();
            AddLabelValue(p, "Service: ", _data.Site);
            
            p = row.Cells[0].AddParagraph();
            AddLabelValue(p, "UET: ", "");
            
            p = row.Cells[0].AddParagraph();
            AddLabelValue(p, "Demandeur: ", _data.RequestedBy);

            var destValue = (_data.ProductionPosts != null && _data.ProductionPosts.Any())
                ? string.Join(", ", _data.ProductionPosts)
                : _data.PreparationPost;
            
            p = row.Cells[0].AddParagraph();
            p.Format.SpaceBefore = "0.2cm";
            AddLabelValue(p, "Dest.: ", destValue);

            // Right Column: Dates
            Table dateTable = row.Cells[1].Elements.AddTable();
            dateTable.Borders.Width = 0;
            Column c = dateTable.AddColumn("5cm");

            Row r = dateTable.AddRow();
            r.Cells[0].AddParagraph("Date de recommande");
            
            r = dateTable.AddRow();
            var cell = r.Cells[0];
            cell.Borders.Width = 2;
            var cp = cell.AddParagraph($"{_generationDate:dd/MM/yyyy} {_generationDate:HH:mm:ss}");
            cp.Format.Alignment = ParagraphAlignment.Center;
            cp.Format.Font.Bold = true;
            cp.Format.SpaceBefore = "2pt";
            cp.Format.SpaceAfter = "2pt";

            r = dateTable.AddRow();
            r.Cells[0].AddParagraph("Date de livraison").Format.SpaceBefore = "5pt";

            r = dateTable.AddRow();
            r.Height = "25pt";
            r.Cells[0].Borders.Width = 2;

        }

        private void AddLabelValue(Paragraph p, string label, string value)
        {
            FormattedText ft = p.AddFormattedText(label);
            ft.Bold = true;
            ft.Underline = Underline.Single;
            p.AddText(value);
        }

        private void ComposeContent(Section section)
        {
            Paragraph p = section.AddParagraph();
            p.Format.SpaceBefore = "0.5cm";

            Table table = section.AddTable();
            table.Borders.Width = 1;
            table.Borders.Color = Colors.Black;

            // Columns definition
            table.AddColumn("2cm");   // N° Art.
            table.AddColumn("6cm");   // Désignation
            table.AddColumn("1.5cm"); // Unité
            table.AddColumn("3cm");   // Lieu de stockage
            table.AddColumn("1.75cm"); // Qté cdée
            table.AddColumn("1.75cm"); // Qté livrée

            // Header Row
            Row header = table.AddRow();
            header.HeadingFormat = true;
            header.Shading.Color = Color.Parse("#FCE5CD");
            header.Borders.Width = 1.5;
            header.Format.Alignment = ParagraphAlignment.Center;
            header.Format.Font.Bold = true;
            header.VerticalAlignment = VerticalAlignment.Center;
            header.Height = "1cm";

            header.Cells[0].AddParagraph("N° Art.");
            header.Cells[1].AddParagraph("Désignation");
            header.Cells[2].AddParagraph("Unité");
            header.Cells[3].AddParagraph("Lieu de\nstockage");
            header.Cells[4].AddParagraph("Qté cdée");
            header.Cells[5].AddParagraph("Qté livrée");

            // Data Rows
            foreach (var line in _data.Lines)
            {
                Row row = table.AddRow();
                row.VerticalAlignment = VerticalAlignment.Center;
                row.Height = "0.6cm";
                row.Format.Alignment = ParagraphAlignment.Center;

                row.Cells[0].AddParagraph(line.Reference ?? "");
                row.Cells[1].AddParagraph(line.Designation ?? "").Format.Alignment = ParagraphAlignment.Left;
                row.Cells[2].AddParagraph(line.Unit ?? "");
                row.Cells[3].AddParagraph(line.Location ?? "");
                row.Cells[4].AddParagraph(line.Quantity.ToString("0.##"));
                row.Cells[5].AddParagraph("");
            }

            if (!string.IsNullOrWhiteSpace(_data.Comment))
            {
                Paragraph comment = section.AddParagraph();
                comment.Format.SpaceBefore = "0.4cm";
                comment.Format.Font.Italic = true;
                comment.AddText($"Commentaire : {_data.Comment}");
            }
        }

        private void ComposeFooter(Section section)
        {
            Paragraph footer = section.Footers.Primary.AddParagraph();
            footer.Format.Font.Size = 10;
            footer.Format.Alignment = ParagraphAlignment.Center;
            
            // Date and Page numbers
            // Since MigraDoc footers can be complex, we can use a table for alignment
            Table footerTable = section.Footers.Primary.AddTable();
            footerTable.AddColumn("8cm");
            footerTable.AddColumn("8cm");
            
            Row row = footerTable.AddRow();
            row.Cells[0].AddParagraph(_generationDate.ToString("dd/MM/yyyy"));
            row.Cells[0].Format.Alignment = ParagraphAlignment.Left;
            
            Paragraph p = row.Cells[1].AddParagraph();
            p.Format.Alignment = ParagraphAlignment.Right;
            p.AddText("Page ");
            p.AddPageField();
            p.AddText("/");
            p.AddNumPagesField();
        }
    }
}
