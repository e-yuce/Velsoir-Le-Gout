using Project.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Project.Services
{
    public class ReceiptPdfService : IReceiptPdfService
    {
        private readonly IWebHostEnvironment _environment;

        public ReceiptPdfService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public byte[] GenerateReceiptPdf(Order order)
        {
            string logoPath = Path.Combine(_environment.WebRootPath, "images", "logo_amblem.png");
            bool logoExists = File.Exists(logoPath);

            string receiptNo = $"VLG-RCP-{order.OrderId:D6}";
            string website = "www.velsoirlegout.com";
            string platformEmail = "support@velsoirlegout.com";

            decimal subtotal = order.OrderItems.Sum(i => i.Subtotal);
            decimal total = order.TotalPrice;

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(35);
                    page.DefaultTextStyle(text => text.FontSize(9).FontColor(Colors.Grey.Darken3));

                    page.Header().Element(header =>
                    {
                        header.Row(row =>
                        {
                            row.RelativeItem().Column(left =>
                            {
                                left.Item().Text("Velsoir Le Gout")
                                    .FontSize(24)
                                    .Bold()
                                    .FontColor("#1f2f46");

                                left.Item().Text("Luxury Catering Marketplace")
                                    .FontSize(10)
                                    .FontColor("#c8a96a");

                                left.Item().PaddingTop(8).Text("ORDER RECEIPT")
                                    .FontSize(15)
                                    .Bold()
                                    .FontColor("#1f2f46");
                            });

                            row.ConstantItem(90).AlignRight().Column(right =>
                            {
                                if (logoExists)
                                {
                                    right.Item()
                                        .Width(70)
                                        .Height(70)
                                        .Image(logoPath)
                                        .FitArea();
                                }
                            });
                        });
                    });

                    page.Content().PaddingVertical(20).Column(column =>
                    {
                        column.Spacing(14);

                        column.Item().Row(row =>
                        {
                            row.RelativeItem().Element(Box).Column(left =>
                            {
                                left.Item().Text("Platform Information")
                                    .FontSize(12)
                                    .Bold()
                                    .FontColor("#1f2f46");

                                left.Item().PaddingTop(6).Text("Velsoir Le Gout");
                                left.Item().Text("Catering marketplace platform");
                                left.Item().Text("Istanbul, Turkiye");
                                left.Item().Text($"Website: {website}");
                                left.Item().Text($"Email: {platformEmail}");
                            });

                            row.ConstantItem(18);

                            row.RelativeItem().Element(Box).Column(right =>
                            {
                                right.Item().Text("Receipt Information")
                                    .FontSize(12)
                                    .Bold()
                                    .FontColor("#1f2f46");

                                right.Item().PaddingTop(6).Text($"Receipt No: {receiptNo}");
                                right.Item().Text($"Order ID: #{order.OrderId}");
                                right.Item().Text($"Receipt Date: {DateTime.UtcNow.ToIstanbul():dd.MM.yyyy HH:mm}");
                                right.Item().Text($"Order Date: {order.CreatedAt.ToIstanbul():dd.MM.yyyy HH:mm}");
                                right.Item().Text($"Event: {order.EventAt.ToIstanbul():dd.MM.yyyy HH:mm}");
                                right.Item().Text($"Order Status: {order.OrderStatus.Label()}");
                            });
                        });

                        column.Item().Element(Box).Column(customer =>
                        {
                            customer.Item().Text("Customer Information")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            customer.Item().PaddingTop(6).Text($"Name: {order.User?.FullName ?? "-"}");
                            customer.Item().Text($"Email: {order.User?.Email ?? "-"}");
                            customer.Item().Text($"Phone: {order.User?.Phone ?? "-"}");
                            customer.Item().Text($"Address: {order.User?.Address ?? "-"}");
                        });

                        column.Item().Text("Purchased Items")
                            .FontSize(13)
                            .Bold()
                            .FontColor("#1f2f46");

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(2);
                                columns.ConstantColumn(45);
                                columns.ConstantColumn(70);
                                columns.ConstantColumn(70);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(HeaderCell).Text("Item");
                                header.Cell().Element(HeaderCell).Text("Caterer");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Qty");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Unit");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Total");
                            });

                            foreach (var item in order.OrderItems)
                            {
                                string catererName = item.MenuItem?.CatererProfile?.BrandName ?? "Catering Partner";

                                table.Cell().Element(BodyCell).Column(itemColumn =>
                                {
                                    itemColumn.Item().Text(item.MenuItemName).SemiBold();

                                    if (item.OrderItemCustomizations.Any())
                                    {
                                        itemColumn.Item().PaddingTop(3).Text("Options:")
                                            .FontSize(8)
                                            .FontColor(Colors.Grey.Darken1);

                                        foreach (var option in item.OrderItemCustomizations)
                                        {
                                            string priceText = option.PriceChange == 0
                                                ? ""
                                                : $" ({option.PriceChange:+0.00;-0.00} TL)";

                                            itemColumn.Item().Text($"- {option.OptionName}{priceText}")
                                                .FontSize(8)
                                                .FontColor(Colors.Grey.Darken1);
                                        }
                                    }
                                });

                                table.Cell().Element(BodyCell).Text(catererName);
                                table.Cell().Element(BodyCell).AlignRight().Text(item.Quantity.ToString());
                                table.Cell().Element(BodyCell).AlignRight().Text($"{item.UnitPrice:0.00} TL");
                                table.Cell().Element(BodyCell).AlignRight().Text($"{item.Subtotal:0.00} TL");
                            }
                        });

                        column.Item().AlignRight().Width(260).Element(totalBox =>
                        {
                            totalBox.Background("#fff8ec")
                                .Border(1)
                                .BorderColor("#c8a96a")
                                .Padding(12)
                                .Column(totalColumn =>
                                {
                                    totalColumn.Item().Row(row =>
                                    {
                                        row.RelativeItem().Text("Subtotal").FontSize(10);
                                        row.RelativeItem().AlignRight().Text($"{subtotal:0.00} TL").FontSize(10);
                                    });

                                    totalColumn.Item().PaddingTop(4).Row(row =>
                                    {
                                        row.RelativeItem().Text("Discount").FontSize(10);
                                        row.RelativeItem().AlignRight().Text("0.00 TL").FontSize(10);
                                    });

                                    totalColumn.Item().PaddingTop(4).BorderTop(1).BorderColor("#c8a96a").PaddingTop(6).Row(row =>
                                    {
                                        row.RelativeItem().Text("Total Paid")
                                            .FontSize(13)
                                            .Bold()
                                            .FontColor("#1f2f46");

                                        row.RelativeItem().AlignRight().Text($"{total:0.00} TL")
                                            .FontSize(13)
                                            .Bold()
                                            .FontColor("#1f2f46");
                                    });
                                });
                        });

                        column.Item().Element(Box).Column(payment =>
                        {
                            payment.Item().Text("Payment Information")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            payment.Item().PaddingTop(6).Text($"Payment Method: {order.PaymentMethod ?? "Demo (no real payment)"}");
                            payment.Item().Text($"Payment Status: {order.PaymentStatus.Label()}");
                            payment.Item().Text($"Payment Date: {order.Payment.PaidAt?.ToIstanbul():dd.MM.yyyy}");

                            if (order.Refund != null)
                            {
                                payment.Item().Text($"Refund: {order.Refund.Amount:0.00} TL");
                            }

                            payment.Item().PaddingTop(6).Text("This receipt was generated electronically.");
                        });

                        column.Item().Text("Note: This is a demonstration: no real payment was taken. This document is not an official tax invoice.")
                            .FontSize(8)
                            .FontColor(Colors.Grey.Darken1);
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Generated by Velsoir Le Gout | ");
                        text.Span(DateTime.UtcNow.ToIstanbul().ToString("dd.MM.yyyy HH:mm"));
                    });
                });
            }).GeneratePdf();
        }

        private static IContainer Box(IContainer container)
        {
            return container
                .Background("#ffffff")
                .Border(1)
                .BorderColor("#eeeeee")
                .Padding(12);
        }

        private static IContainer HeaderCell(IContainer container)
        {
            return container
                .Background("#1f2f46")
                .PaddingVertical(6)
                .PaddingHorizontal(6)
                .DefaultTextStyle(text => text.FontColor(Colors.White).FontSize(9).Bold());
        }

        private static IContainer BodyCell(IContainer container)
        {
            return container
                .BorderBottom(1)
                .BorderColor("#eeeeee")
                .PaddingVertical(7)
                .PaddingHorizontal(6);
        }
    }
}