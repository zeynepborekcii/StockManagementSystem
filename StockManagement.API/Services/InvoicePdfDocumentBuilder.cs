using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using StockManagement.Application.Invoices.Dtos;
using StockManagement.Domain.Enums;

namespace StockManagement.API.Services;

public static class InvoicePdfDocumentBuilder
{
    private static readonly CultureInfo PdfCulture = CultureInfo.InvariantCulture;

    public static byte[] Build(InvoiceDto invoice, string? language)
    {
        var labels = InvoicePdfLabels.From(language);

        return Document
            .Create(container => ComposeDocument(container, invoice, labels))
            .GeneratePdf();
    }

    private static void ComposeDocument(IDocumentContainer container, InvoiceDto invoice, InvoicePdfLabels labels)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(36);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(text => text.FontSize(9).FontColor(Colors.Grey.Darken4));

            page.Header().Element(content => ComposeHeader(content, invoice, labels));
            page.Content().PaddingVertical(16).Element(content => ComposeContent(content, invoice, labels));
            page.Footer().Element(content => ComposeFooter(content, invoice, labels));
        });
    }

    private static void ComposeHeader(IContainer container, InvoiceDto invoice, InvoicePdfLabels labels)
    {
        container
            .Background(Colors.Grey.Darken4)
            .Padding(18)
            .Column(column =>
            {
                column.Spacing(8);

                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(left =>
                    {
                        left.Item().Text("Stock Management System")
                            .FontSize(11)
                            .FontColor(Colors.White)
                            .SemiBold();

                        left.Item().Text(labels.InvoiceTitle(invoice.Type))
                            .FontSize(24)
                            .FontColor(Colors.White)
                            .Bold();
                    });

                    row.ConstantItem(178).Column(right =>
                    {
                        right.Spacing(5);
                        HeaderValue(right, labels.InvoiceNo, invoice.InvoiceNumber);
                        HeaderValue(right, labels.Date, invoice.InvoiceDate.ToString("yyyy-MM-dd HH:mm", PdfCulture));
                        HeaderValue(right, labels.Type, labels.InvoiceTypeText(invoice.Type));
                    });
                });
            });
    }

    private static void HeaderValue(ColumnDescriptor column, string label, string value)
    {
        column.Item().Row(row =>
        {
            row.ConstantItem(68).Text(label).FontColor(Colors.Grey.Lighten2).FontSize(8).SemiBold();
            row.RelativeItem().Text(FormatValue(value)).FontColor(Colors.White).FontSize(9).SemiBold();
        });
    }

    private static void ComposeContent(IContainer container, InvoiceDto invoice, InvoicePdfLabels labels)
    {
        container.Column(column =>
        {
            column.Spacing(16);

            column.Item().Element(content => ComposeInfoCards(content, invoice, labels));
            column.Item().Element(content => ComposeLinesTable(content, invoice, labels));
            column.Item().AlignRight().Width(210).Element(content => ComposeTotals(content, invoice, labels));
        });
    }

    private static void ComposeInfoCards(IContainer container, InvoiceDto invoice, InvoicePdfLabels labels)
    {
        var partyLabel = invoice.Type == InvoiceType.Sales ? labels.Customer : labels.Supplier;
        var partyName = invoice.Type == InvoiceType.Sales ? invoice.CustomerName : invoice.SupplierName;

        container.Column(column =>
        {
            column.Spacing(12);

            column.Item().Row(row =>
            {
                row.RelativeItem().Element(content => InfoCard(content, partyLabel, FormatValue(partyName), null));
                row.ConstantItem(12);
                row.RelativeItem().Element(content => InfoCard(
                    content,
                    labels.Warehouse,
                    FormatValue(invoice.WarehouseName),
                    $"{labels.Code}: {FormatValue(invoice.WarehouseCode)}"));
            });

            column.Item().Row(row =>
            {
                row.RelativeItem().Element(content => InfoCard(
                    content,
                    labels.CreatedBy,
                    FormatValue(invoice.CreatedByEmail, "System"),
                    invoice.CreatedOnUtc.ToString("yyyy-MM-dd HH:mm", PdfCulture)));

                row.ConstantItem(12);

                row.RelativeItem().Element(content => InfoCard(
                    content,
                    labels.Notes,
                    FormatValue(invoice.Notes, labels.NoNotesRecorded),
                    null));
            });
        });
    }

    private static void InfoCard(IContainer container, string label, string primary, string? secondary)
    {
        container
            .MinHeight(72)
            .Background(Colors.Grey.Lighten5)
            .Border(1)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(12)
            .Column(column =>
            {
                column.Spacing(6);
                column.Item().Text(label).FontSize(8).FontColor(Colors.Grey.Darken1).SemiBold();
                column.Item().Text(primary).FontSize(11).FontColor(Colors.BlueGrey.Darken4).SemiBold();

                if (!string.IsNullOrWhiteSpace(secondary))
                {
                    column.Item().Text(secondary).FontSize(8).FontColor(Colors.BlueGrey.Darken1);
                }
            });
    }

    private static void ComposeLinesTable(IContainer container, InvoiceDto invoice, InvoicePdfLabels labels)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(2.4f);
                columns.RelativeColumn(1.1f);
                columns.RelativeColumn(0.9f);
                columns.RelativeColumn(1.2f);
                columns.RelativeColumn(1.0f);
                columns.RelativeColumn(1.2f);
                columns.RelativeColumn(1.3f);
            });

            table.Header(header =>
            {
                header.Cell().Element(content => HeaderCell(content, labels.Product));
                header.Cell().Element(content => HeaderCell(content, labels.Sku));
                header.Cell().Element(content => HeaderCell(content, labels.Qty));
                header.Cell().Element(content => HeaderCell(content, labels.Unit));
                header.Cell().Element(content => HeaderCell(content, labels.VatRate));
                header.Cell().Element(content => HeaderCell(content, labels.VatAmount));
                header.Cell().Element(content => HeaderCell(content, labels.LineTotal));
            });

            foreach (var line in invoice.Lines)
            {
                BodyCell(table, FormatValue(line.ProductName));
                BodyCell(table, FormatValue(line.ProductSku));
                BodyCell(table, Amount(line.Quantity), alignRight: true);
                BodyCell(table, Amount(line.UnitPrice), alignRight: true);
                BodyCell(table, $"{Amount(line.VatRate)}%", alignRight: true);
                BodyCell(table, Amount(line.VatAmount), alignRight: true);
                BodyCell(table, Amount(line.LineTotal), alignRight: true, bold: true);
            }
        });
    }

    private static void HeaderCell(IContainer cell, string text)
    {
        cell
            .Background(Colors.Grey.Lighten4)
            .Border(1)
            .BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(7)
            .PaddingHorizontal(6)
            .Text(text)
            .FontSize(8)
            .FontColor(Colors.BlueGrey.Darken2)
            .SemiBold();
    }

    private static void BodyCell(TableDescriptor table, string text, bool alignRight = false, bool bold = false)
    {
        var cell = table.Cell()
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten3)
            .PaddingVertical(7)
            .PaddingHorizontal(6);

        var descriptor = alignRight ? cell.AlignRight().Text(text) : cell.Text(text);
        descriptor.FontSize(8).FontColor(Colors.BlueGrey.Darken4);

        if (bold)
        {
            descriptor.SemiBold();
        }
    }

    private static void ComposeTotals(IContainer container, InvoiceDto invoice, InvoicePdfLabels labels)
    {
        container
            .Background(Colors.Grey.Lighten5)
            .Border(1)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(12)
            .Column(column =>
            {
                column.Spacing(8);
                TotalRow(column, labels.Subtotal, Amount(invoice.Subtotal));
                TotalRow(column, labels.VatTotal, Amount(invoice.VatTotal));
                column.Item().BorderTop(1).BorderColor(Colors.Grey.Lighten2).PaddingTop(8);
                TotalRow(column, labels.GrandTotal, Amount(invoice.GrandTotal), emphasize: true);
            });
    }

    private static void TotalRow(ColumnDescriptor column, string label, string value, bool emphasize = false)
    {
        column.Item().Row(row =>
        {
            row.RelativeItem().Text(label)
                .FontSize(emphasize ? 10 : 9)
                .FontColor(Colors.BlueGrey.Darken2)
                .SemiBold();

            row.RelativeItem().AlignRight().Text(value)
                .FontSize(emphasize ? 11 : 9)
                .FontColor(Colors.BlueGrey.Darken4)
                .Bold();
        });
    }

    private static void ComposeFooter(IContainer container, InvoiceDto invoice, InvoicePdfLabels labels)
    {
        container
            .BorderTop(1)
            .BorderColor(Colors.Grey.Lighten3)
            .PaddingTop(8)
            .Row(row =>
            {
                row.RelativeItem().Text($"{labels.GeneratedBy}: {FormatValue(invoice.CreatedByEmail, "System")}")
                    .FontSize(7)
                    .FontColor(Colors.Grey.Darken1);

                row.RelativeItem().AlignRight().Text(labels.ElectronicDocument)
                    .FontSize(7)
                    .FontColor(Colors.Grey.Darken1);
            });
    }

    private static string Amount(decimal value) => value.ToString("0.00", PdfCulture);

    private static string FormatValue(string? value, string fallback = "-") =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    private sealed record InvoicePdfLabels(
        string PurchaseInvoice,
        string SalesInvoice,
        string InvoiceNo,
        string Date,
        string Type,
        string Supplier,
        string Customer,
        string Warehouse,
        string Code,
        string CreatedBy,
        string Notes,
        string NoNotesRecorded,
        string Product,
        string Sku,
        string Qty,
        string Unit,
        string VatRate,
        string VatAmount,
        string LineTotal,
        string Subtotal,
        string VatTotal,
        string GrandTotal,
        string GeneratedBy,
        string ElectronicDocument)
    {
        public static InvoicePdfLabels From(string? language)
        {
            var normalizedLanguage = language?.Trim().ToLowerInvariant();
            return normalizedLanguage?.StartsWith("en", StringComparison.Ordinal) == true ? English : Turkish;
        }

        public string InvoiceTitle(InvoiceType type) => type == InvoiceType.Sales ? SalesInvoice : PurchaseInvoice;

        public string InvoiceTypeText(InvoiceType type) => InvoiceTitle(type);

        private static readonly InvoicePdfLabels Turkish = new(
            "Alış Faturası",
            "Satış Faturası",
            "Fatura No",
            "Tarih",
            "Tür",
            "Tedarikçi",
            "Müşteri",
            "Depo",
            "Kod",
            "Oluşturan",
            "Notlar",
            "Not girilmedi",
            "Ürün",
            "SKU",
            "Miktar",
            "Birim Fiyat",
            "KDV Oranı",
            "KDV Tutarı",
            "Satır Toplamı",
            "Ara Toplam",
            "KDV Toplamı",
            "Genel Toplam",
            "Oluşturan kullanıcı",
            "Bu belge sistem tarafından elektronik olarak oluşturulmuştur.");

        private static readonly InvoicePdfLabels English = new(
            "Purchase Invoice",
            "Sales Invoice",
            "Invoice No",
            "Date",
            "Type",
            "Supplier",
            "Customer",
            "Warehouse",
            "Code",
            "Created By",
            "Notes",
            "No notes recorded",
            "Product",
            "SKU",
            "Qty",
            "Unit Price",
            "VAT Rate",
            "VAT Amount",
            "Line Total",
            "Subtotal",
            "VAT Total",
            "Grand Total",
            "Generated by",
            "This document was generated electronically by the system.");
    }
}
