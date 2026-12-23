using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ShopSphere.Application.Common.Exceptions;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Infrastructure.Persistence;

namespace ShopSphere.Infrastructure.Documents;

public sealed class QuestPdfInvoiceGenerator(ShopSphereDbContext dbContext) : IInvoiceGenerator
{
    public async Task<byte[]> GenerateOrderInvoicePdfAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var order = await dbContext.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new NotFoundException("Order", orderId);

        var shippingAddress = TryFormatAddress(order.ShippingAddressJson);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Grey.Darken3));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("ShopSphere").FontSize(22).Bold().FontColor(Colors.Blue.Darken3);
                        col.Item().Text("Enterprise E-Commerce Platform").FontSize(9).FontColor(Colors.Grey.Medium);
                    });
                    row.ConstantItem(200).AlignRight().Column(col =>
                    {
                        col.Item().Text("TAX INVOICE").FontSize(14).Bold();
                        col.Item().Text($"Invoice #: INV-{order.OrderNumber}");
                        col.Item().Text($"Date: {order.CreatedAt:yyyy-MM-dd}");
                        col.Item().Text($"Status: {order.Status}");
                    });
                });

                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Billed To").Bold().FontColor(Colors.Blue.Darken3);
                            c.Item().Text($"{order.User.FirstName} {order.User.LastName}");
                            c.Item().Text(order.User.Email);
                        });
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Shipping Address").Bold().FontColor(Colors.Blue.Darken3);
                            c.Item().Text(shippingAddress);
                        });
                    });

                    col.Item().PaddingTop(20).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(4);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(1.8f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Product").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("SKU").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("Qty").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("Unit Price").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("Tax").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("Total").Bold();
                        });

                        foreach (var item in order.Items)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text(item.ProductNameSnapshot);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Text(item.SkuSnapshot);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).AlignRight().Text(item.Quantity.ToString());
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).AlignRight().Text($"{order.Currency} {item.UnitPrice:N2}");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).AlignRight().Text($"{order.Currency} {item.TaxAmount:N2}");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(6).AlignRight().Text($"{order.Currency} {item.LineTotal:N2}");
                        }
                    });

                    col.Item().PaddingTop(16).AlignRight().Width(240).Column(totals =>
                    {
                        totals.Item().Row(r => { r.RelativeItem().Text("Subtotal:"); r.AutoItem().Text($"{order.Currency} {order.SubTotal:N2}"); });
                        if (order.DiscountAmount > 0)
                            totals.Item().Row(r => { r.RelativeItem().Text($"Discount ({order.CouponCode}):"); r.AutoItem().Text($"-{order.Currency} {order.DiscountAmount:N2}"); });
                        totals.Item().Row(r => { r.RelativeItem().Text("Tax:"); r.AutoItem().Text($"{order.Currency} {order.TaxAmount:N2}"); });
                        totals.Item().Row(r => { r.RelativeItem().Text("Shipping:"); r.AutoItem().Text($"{order.Currency} {order.ShippingFee:N2}"); });
                        totals.Item().PaddingTop(6).BorderTop(1).Row(r =>
                        {
                            r.RelativeItem().Text("Grand Total:").Bold().FontSize(12);
                            r.AutoItem().Text($"{order.Currency} {order.TotalAmount:N2}").Bold().FontSize(12);
                        });
                    });
                });

                page.Footer().AlignCenter().Text("Thank you for shopping with ShopSphere! This is a computer-generated invoice.").FontSize(8).FontColor(Colors.Grey.Medium);
            });
        });

        return document.GeneratePdf();
    }

    private static string TryFormatAddress(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var parts = new List<string>();
            foreach (var prop in new[] { "FullName", "AddressLine1", "AddressLine2", "City", "State", "PostalCode", "Country" })
            {
                if (doc.RootElement.TryGetProperty(prop, out var val) && !string.IsNullOrWhiteSpace(val.GetString()))
                    parts.Add(val.GetString()!);
            }
            return string.Join(", ", parts);
        }
        catch
        {
            return json;
        }
    }
}

