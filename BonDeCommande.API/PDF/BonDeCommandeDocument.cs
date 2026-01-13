using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using BonDeCommande.Shared.Models;

namespace BonDeCommande.API.Pdf
{
    public class BonDeCommandeDocument : IDocument
    {
        private readonly CartPdfDto _data;

        public BonDeCommandeDocument(CartPdfDto data)
        {
            _data = data;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.DefaultTextStyle(x => x.FontFamily("Arial"));
                page.Margin(30);
                page.Header().Element(Header);
                page.Content().Element(Content);
                page.Footer().Element(Footer);
            });
        }

        private void Header(IContainer container)
        {
            container.Column(col =>
            {
                col.Item().Text("F.BAILLY - modèle du 01/09/10").FontSize(8);

                col.Item().AlignCenter().Text("BON DE COMMANDE")
                    .FontSize(24).Bold().Italic();

                col.Item().PaddingTop(20).Row(row =>
                {
                    row.RelativeItem().Column(infoCol =>
                    {
                        infoCol.Item().Text(t => { t.Span("Service: ").Bold().Underline(); t.Span(_data.Site); });
                        infoCol.Item().Text(t => { t.Span("UET: ").Bold().Underline(); t.Span(""); });
                        infoCol.Item().Text(t => { t.Span("Poste: ").Bold().Underline(); t.Span(_data.Workstation); });
                        infoCol.Item().Text(t => { t.Span("Poste/Nom: ").Bold().Underline(); t.Span($"Poste : {_data.Workstation}"); });
                        infoCol.Item().PaddingTop(5).Text(t => { t.Span("Dest.: ").Bold().Underline(); t.Span(_data.PreparationPost); });
                    });

                    row.ConstantItem(150).Column(dateCol =>
                    {
                        dateCol.Item().Text("Date de recommande");
                        dateCol.Item().Border(2).Background(Colors.White).Padding(5).AlignCenter().Text($"{DateTime.Now:dd/MM/yyyy} {DateTime.Now:HH:mm:ss}").Bold();
                        
                        dateCol.Item().PaddingTop(5).Text("Date de livraison");
                        dateCol.Item().Border(2).Background(Colors.White).Padding(5).ShowOnce().Height(25);
                    });
                });
            });
        }

        private void Content(IContainer container)
        {
            container.PaddingTop(20).Column(col =>
            {
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(60);
                        columns.RelativeColumn();
                        columns.ConstantColumn(60);
                        columns.ConstantColumn(80);
                        columns.ConstantColumn(60);
                        columns.ConstantColumn(60);
                    });

                    table.Header(header =>
                    {
                        header.Cell().RowSpan(1).Border(2).Background("#FCE5CD").AlignCenter().AlignMiddle().Text("N° Art.").Bold();
                        header.Cell().RowSpan(1).Border(2).Background("#FCE5CD").AlignCenter().AlignMiddle().Text("Désignation").Bold();
                        header.Cell().RowSpan(1).Border(2).Background("#FCE5CD").AlignCenter().AlignMiddle().Text("Unité").Bold();
                        header.Cell().RowSpan(1).Border(2).Background("#FCE5CD").AlignCenter().AlignMiddle().Text("Lieu de\nstockage").Bold();
                        header.Cell().RowSpan(1).Border(2).Background("#FCE5CD").AlignCenter().AlignMiddle().Text("Qté cdée").Bold();
                        header.Cell().RowSpan(1).Border(2).Background("#FCE5CD").AlignCenter().AlignMiddle().Text("Qté livrée").Bold();
                    });

                    foreach (var line in _data.Lines)
                    {
                        table.Cell().Border(1).Padding(2).AlignCenter().AlignMiddle().Text(line.Reference ?? "");
                        table.Cell().Border(1).Padding(2).AlignLeft().AlignMiddle().Text(line.Designation ?? "");
                        table.Cell().Border(1).Padding(2).AlignCenter().AlignMiddle().Text(line.Unit ?? "");
                        table.Cell().Border(1).Padding(2).Text("");
                        table.Cell().Border(1).Padding(2).AlignCenter().AlignMiddle().Text(line.Quantity.ToString("0.##"));
                        table.Cell().Border(1).Padding(2).Text("");
                    }
                });

                if (!string.IsNullOrWhiteSpace(_data.Comment))
                {
                    col.Item().PaddingTop(15).Text($"Commentaire : {_data.Comment}").Italic();
                }
            });
        }

        private void Footer(IContainer container)
        {
            container.Row(row =>
            {
                row.RelativeItem().AlignCenter().Text(DateTime.Now.ToString("dd/MM/yyyy"));
                row.RelativeItem().AlignRight().Text(x =>
                {
                    x.Span("Page ");
                    x.CurrentPageNumber();
                    x.Span("/");
                    x.TotalPages();
                });
            });
        }

        public byte[] GeneratePdf()
        {
            return Document
                .Create(container => Compose(container))
                .GeneratePdf();
        }
    }
}
