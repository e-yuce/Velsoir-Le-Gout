using Project.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Project.Services
{
    public class AgreementPdfService : IAgreementPdfService
    {
        private readonly IWebHostEnvironment _environment;

        public AgreementPdfService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public byte[] GenerateAgreementPdf(Order order)
        {
            string logoPath = Path.Combine(_environment.WebRootPath, "images", "logo_amblem.png");
            bool logoExists = File.Exists(logoPath);

            string agreementNo = $"VLG-AGR-{order.OrderId:D6}";
            string platformName = "Velsoir Le Gout";
            string platformEmail = "support@velsoirlegout.com";
            string platformWebsite = "www.velsoirlegout.com";

            var caterers = order.OrderItems
                .Where(i => i.MenuItem?.CatererProfile != null)
                .Select(i => i.MenuItem!.CatererProfile)
                .DistinctBy(c => c.CatererProfileId)
                .ToList();

            string catererNames = caterers.Count == 0
                ? "Catering Partner"
                : string.Join(", ", caterers.Select(c => c.BrandName));

            decimal orderSubtotal = order.OrderItems.Sum(i => i.Subtotal);
            decimal totalAmount = order.TotalPrice;

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(35);
                    page.DefaultTextStyle(text => text.FontSize(9).FontColor(Colors.Grey.Darken3));

                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text(platformName)
                                .FontSize(24)
                                .Bold()
                                .FontColor("#1f2f46");

                            left.Item().Text("Luxury Catering Marketplace")
                                .FontSize(10)
                                .FontColor("#c8a96a");

                            left.Item().PaddingTop(8).Text("USER CATERING SERVICE AGREEMENT")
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

                    page.Content().PaddingVertical(20).Column(column =>
                    {
                        column.Spacing(11);

                        column.Item().Element(Box).Column(info =>
                        {
                            info.Item().Text("Agreement Summary")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            info.Item().PaddingTop(6).Text($"Agreement No: {agreementNo}");
                            info.Item().Text($"Related Order ID: #{order.OrderId}");
                            info.Item().Text($"Generated Date: {DateTime.UtcNow.ToIstanbul():dd.MM.yyyy HH:mm}");
                            info.Item().Text($"Order Date: {order.CreatedAt.ToIstanbul():dd.MM.yyyy HH:mm}");
                            info.Item().Text($"Event: {order.EventAt.ToIstanbul():dd.MM.yyyy HH:mm}");
                            info.Item().Text($"Event Address: {order.EventAddress}, {order.EventDistrict}");
                            info.Item().Text($"Event Contact: {order.ContactName}, {order.ContactPhone}");
                            info.Item().Text($"Order Status: {order.OrderStatus.Label()}");
                            info.Item().Text($"Payment Status: {order.PaymentStatus.Label()}");
                            info.Item().Text($"Total Agreement Amount: {totalAmount:0.00} TL").Bold();
                        });

                        column.Item().Element(Box).Column(parties =>
                        {
                            parties.Item().Text("1. Parties")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            parties.Item().PaddingTop(6).Text("1.1. Customer").Bold();
                            parties.Item().Text($"Name: {order.User?.FullName ?? "-"}");
                            parties.Item().Text($"Email: {order.User?.Email ?? "-"}");
                            parties.Item().Text($"Phone: {order.User?.Phone ?? "-"}");
                            parties.Item().Text($"Address: {order.User?.Address ?? "-"}");

                            parties.Item().PaddingTop(8).Text("1.2. Caterer / Service Provider").Bold();

                            if (caterers.Count == 0)
                            {
                                parties.Item().Text("Caterer information could not be found for this order.");
                            }
                            else
                            {
                                foreach (var caterer in caterers)
                                {
                                    parties.Item().Text($"{caterer.BrandName}");
                                    parties.Item().Text($"Address: {caterer.Address ?? "-"}");
                                    parties.Item().Text($"Contact Email: {caterer.User?.Email ?? "-"}");
                                    parties.Item().PaddingBottom(4);
                                }
                            }

                            parties.Item().PaddingTop(8).Text("1.3. Platform").Bold();
                            parties.Item().Text($"{platformName} operates as a catering marketplace platform connecting customers and caterers.");
                            parties.Item().Text($"Website: {platformWebsite}");
                            parties.Item().Text($"Support Email: {platformEmail}");
                        });

                        column.Item().Element(Box).Column(subject =>
                        {
                            subject.Item().Text("2. Subject of the Agreement")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            subject.Item().PaddingTop(6).Text(
                                "This Agreement defines the order-specific terms between the Customer and the Caterer for the catering services selected through the Velsoir Le Gout platform."
                            );

                            subject.Item().Text(
                                "The Agreement is generated automatically from the order data. The ordered items, selected customization options, quantities, prices, customer information, caterer information, order time, payment status, and order status are inserted dynamically by the system."
                            );
                        });

                        column.Item().Text("3. Ordered Catering Services")
                            .FontSize(12)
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
                                header.Cell().Element(HeaderCell).Text("Service / Item");
                                header.Cell().Element(HeaderCell).Text("Caterer");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Qty");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Unit");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Total");
                            });

                            foreach (var item in order.OrderItems)
                            {
                                string itemCatererName = item.MenuItem?.CatererProfile?.BrandName ?? "Catering Partner";

                                table.Cell().Element(BodyCell).Column(itemColumn =>
                                {
                                    itemColumn.Item().Text(item.MenuItemName).SemiBold();

                                    if (item.OrderItemCustomizations.Any())
                                    {
                                        itemColumn.Item().PaddingTop(3).Text("Selected Options:")
                                            .FontSize(8)
                                            .FontColor(Colors.Grey.Darken1);

                                        foreach (var option in item.OrderItemCustomizations)
                                        {
                                            string priceText = option.PriceChange == 0
                                                ? ""
                                                : $" ({option.PriceChange:+0.00;-0.00} TL)";

                                            itemColumn.Item().Text($"- {option.OptionName}{priceText}. {AllergenText.Describe(option.Allergens)}")
                                                .FontSize(8)
                                                .FontColor(Colors.Grey.Darken1);
                                        }
                                    }
                                    else
                                    {
                                        itemColumn.Item().PaddingTop(3).Text("No selected customization")
                                            .FontSize(8)
                                            .FontColor(Colors.Grey.Darken1);
                                    }
                                });

                                table.Cell().Element(BodyCell).Text(itemCatererName);
                                table.Cell().Element(BodyCell).AlignRight().Text(item.Quantity.ToString());
                                table.Cell().Element(BodyCell).AlignRight().Text($"{item.UnitPrice:0.00} TL");
                                table.Cell().Element(BodyCell).AlignRight().Text($"{item.Subtotal:0.00} TL");
                            }
                        });

                        column.Item().Element(Box).Column(payment =>
                        {
                            payment.Item().Text("4. Payment, Collection, and Non-Payment")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            payment.Item().PaddingTop(6).Text($"4.1. Total Order Amount: {totalAmount:0.00} TL").Bold();
                            payment.Item().Text($"4.2. Subtotal: {orderSubtotal:0.00} TL");
                            payment.Item().Text($"4.3. Payment Method: {order.PaymentMethod ?? "Demo (no real payment)"}");
                            payment.Item().Text($"4.4. Payment Status: {order.PaymentStatus.Label()}");

                            payment.Item().PaddingTop(6).Text(
                                "4.5. This is a demonstration system. No real payment is processed and no card details are collected."
                            );

                            payment.Item().Text(
                                "4.6. In a real commercial use case, the Customer would be responsible for paying the full order amount shown in this Agreement using the payment method accepted by the platform or the caterer."
                            );

                            payment.Item().Text(
                                "4.7. The platform may collect the order amount from the Customer on behalf of the relevant Caterer and record the order as paid after payment confirmation."
                            );

                            payment.Item().Text(
                                "4.8. If the Customer fails to pay an amount that is due, the Caterer and/or the platform may suspend preparation, cancel the order, restrict access to services, or request payment by written notice."
                            );

                            payment.Item().Text(
                                "4.9. If the unpaid amount remains unpaid after written notice, the outstanding amount may be subject to legal collection proceedings. The non-paying party may be responsible for collection costs, reasonable legal expenses, court fees, and other damages caused by non-payment, to the extent permitted by applicable law."
                            );

                            payment.Item().Text(
                                "4.10. The system records, order logs, payment logs, generated receipt, and this Agreement may be used as supporting evidence for order confirmation, payment status, and the parties' obligations."
                            );
                        });

                        column.Item().Element(Box).Column(customerObligations =>
                        {
                            customerObligations.Item().Text("5. Customer Obligations")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            customerObligations.Item().PaddingTop(6).Text(
                                "5.1. The Customer is responsible for providing correct name, email, phone number, address, and location information."
                            );

                            customerObligations.Item().Text(
                                "5.2. The Customer must review the selected menu items, quantities, customization options, delivery or service details, and total amount before confirming the order."
                            );

                            customerObligations.Item().Text(
                                "5.3. The Customer must be reachable through the contact information provided for order confirmation, delivery coordination, or service-related communication."
                            );

                            customerObligations.Item().Text(
                                "5.4. The Customer must not misuse the platform, provide false order information, use another person's personal information without permission, or place orders for unlawful purposes."
                            );

                            customerObligations.Item().Text(
                                "5.5. If the Customer provides incorrect or incomplete information and this causes failed delivery, incorrect preparation, delay, cancellation, or additional cost, the Customer may be responsible for the resulting consequences."
                            );
                        });

                        column.Item().Element(Box).Column(catererObligations =>
                        {
                            catererObligations.Item().Text("6. Caterer Obligations")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            catererObligations.Item().PaddingTop(6).Text(
                                "6.1. The Caterer is responsible for preparing the selected items according to the confirmed order, selected customization options, quantities, and reasonable service expectations."
                            );

                            catererObligations.Item().Text(
                                "6.2. The Caterer is responsible for keeping menu information, prices, item availability, descriptions, images, and customization options accurate and up to date."
                            );

                            catererObligations.Item().Text(
                                "6.3. If any ordered item or selected option is unavailable, the Caterer should notify the Customer or platform as soon as possible and should not replace items without reasonable confirmation."
                            );

                            catererObligations.Item().Text(
                                "6.4. The Caterer is responsible for food quality, hygiene, freshness, packaging, preparation, service conduct, and compliance with applicable food safety rules."
                            );

                            catererObligations.Item().Text(
                                "6.5. The Caterer must not use Customer contact details for advertising, marketing, unrelated communication, or sharing with third parties."
                            );

                            catererObligations.Item().Text(
                                "6.6. If the Caterer fails to provide the ordered service correctly, provides missing or unsuitable items, or causes avoidable delay, the Customer may request correction, cancellation, refund review, or other reasonable remedy."
                            );
                        });

                        column.Item().Element(Box).Column(platformRole =>
                        {
                            platformRole.Item().Text("7. Platform Role")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            platformRole.Item().PaddingTop(6).Text(
                                "7.1. Velsoir Le Gout acts as a marketplace platform that brings Customers and Caterers together."
                            );

                            platformRole.Item().Text(
                                "7.2. Unless explicitly stated otherwise, Velsoir Le Gout is not the direct caterer and does not itself prepare the food or catering service."
                            );

                            platformRole.Item().Text(
                                "7.3. The platform provides system functions such as menu listing, order flow, demo checkout, receipt generation, agreement generation, email notification, ratings, logging, and location-based filtering."
                            );

                            platformRole.Item().Text(
                                "7.4. The platform may share necessary order information with the relevant Caterer only for preparing, managing, and completing the order."
                            );

                            platformRole.Item().Text(
                                "7.5. The platform may keep system logs and order records for security, dispute review, technical troubleshooting, and demonstration."
                            );
                        });

                        column.Item().Element(Box).Column(cancellation =>
                        {
                            cancellation.Item().Text("8. Cancellation, Refund Review, and Service Problems")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            cancellation.Item().PaddingTop(6).Text(
                                "8.1. If the order cannot be prepared because of item unavailability, incorrect menu information, technical error, force majeure, or other reasonable cause, the order may be cancelled or revised."
                            );

                            cancellation.Item().Text(
                                "8.2. If the Customer receives missing, incorrect, damaged, or unsuitable items, the Customer may request a review through the platform or directly with the Caterer."
                            );

                            cancellation.Item().Text(
                                "8.3. Depending on the problem, the available remedy may include correction, replacement, partial refund review, full cancellation review, or another reasonable solution."
                            );

                            cancellation.Item().Text(
                                "8.4. If the problem is caused by the Caterer, the Caterer may be responsible for the related refund, correction cost, or reasonable damages."
                            );

                            cancellation.Item().Text(
                                "8.5. If the problem is caused by the Customer's incorrect information, absence, refusal to receive the order, or misuse of the system, the Customer may not be entitled to a refund."
                            );
                        });

                        column.Item().Element(Box).Column(privacy =>
                        {
                            privacy.Item().Text("9. Confidentiality and Data Use")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            privacy.Item().PaddingTop(6).Text(
                                "9.1. Customer information shared with the Caterer must be used only for the fulfilment of the related order."
                            );

                            privacy.Item().Text(
                                "9.2. The Caterer must not store, sell, publish, transfer, or use Customer information for marketing or unrelated purposes."
                            );

                            privacy.Item().Text(
                                "9.3. The parties must not publicly share order details, personal information, addresses, phone numbers, payment details, or private communications."
                            );

                            privacy.Item().Text(
                                "9.4. System records, order details, emails, receipt documents, and agreement documents may be stored by the platform for order tracking, security, logging, and dispute review."
                            );
                        });

                        column.Item().Element(Box).Column(liability =>
                        {
                            liability.Item().Text("10. Liability and Indemnity")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            liability.Item().PaddingTop(6).Text(
                                "10.1. Each party is responsible for its own breach of this Agreement, unlawful conduct, negligence, misuse of the system, or failure to perform its obligations."
                            );

                            liability.Item().Text(
                                "10.2. The Caterer is responsible for the accuracy of its menu information and for the preparation and quality of the catering services it provides."
                            );

                            liability.Item().Text(
                                "10.3. The Customer is responsible for the accuracy of the information provided during the order and for payment obligations related to the order."
                            );

                            liability.Item().Text(
                                "10.4. If one party causes loss, damage, legal claim, administrative penalty, chargeback, collection cost, or dispute through its own breach, that party may be responsible for compensating the affected party to the extent permitted by law."
                            );
                        });

                        column.Item().Element(Box).Column(forceMajeure =>
                        {
                            forceMajeure.Item().Text("11. Force Majeure")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            forceMajeure.Item().PaddingTop(6).Text(
                                "Neither party shall be responsible for failure or delay caused by events beyond reasonable control, including natural disasters, severe weather, fire, war, strike, epidemic, government restrictions, power outage, internet failure, cyber incident, or major technical failure."
                            );

                            forceMajeure.Item().Text(
                                "During a force majeure event, affected obligations may be suspended for the duration of the event. The parties should make reasonable efforts to reduce delay and communicate the situation."
                            );
                        });

                        column.Item().Element(Box).Column(term =>
                        {
                            term.Item().Text("12. Termination and Restriction of Service")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            term.Item().PaddingTop(6).Text(
                                "12.1. This order-specific Agreement becomes effective when the order is confirmed and remains effective until the order-related rights and obligations are completed."
                            );

                            term.Item().Text(
                                "12.2. If a party materially breaches this Agreement, the affected party may request correction, suspend performance, cancel the order, restrict service access, or pursue legal remedies."
                            );

                            term.Item().Text(
                                "12.3. If a party fails to pay amounts due, misuses personal data, provides false information, commits fraud, threatens another party, or repeatedly violates platform rules, the platform may restrict or terminate access to the relevant service."
                            );

                            term.Item().Text(
                                "12.4. Termination does not remove payment obligations, confidentiality obligations, liability for prior breach, or rights that already arose before termination."
                            );
                        });

                        column.Item().Element(Box).Column(dispute =>
                        {
                            dispute.Item().Text("13. Governing Law, Dispute Review, and Evidence")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            dispute.Item().PaddingTop(6).Text(
                                "13.1. This system is prepared for demonstration purposes. In a real deployment, the applicable law and competent courts would be defined according to the business location and legal requirements."
                            );

                            dispute.Item().Text(
                                "13.2. The parties should first try to resolve order-related disputes in good faith through communication and review of order records."
                            );

                            dispute.Item().Text(
                                "13.3. Order records, system logs, email notifications, payment status records, generated receipt, and this Agreement may be used as evidence of the order details, selected options, payment status, and party obligations."
                            );

                            dispute.Item().Text(
                                "13.4. If a dispute cannot be resolved through internal review, the affected party may pursue available legal remedies, including debt collection or court proceedings where applicable."
                            );
                        });

                        column.Item().Element(Box).Column(signature =>
                        {
                            signature.Item().Text("14. Confirmation and Signatures")
                                .FontSize(12)
                                .Bold()
                                .FontColor("#1f2f46");

                            signature.Item().PaddingTop(6).Text(
                                "This Agreement has been generated dynamically from the order data in the Velsoir Le Gout system. It may be used by the Caterer and Customer as an order-specific service confirmation document."
                            );

                            signature.Item().PaddingTop(18).Row(row =>
                            {
                                row.RelativeItem().Column(left =>
                                {
                                    left.Item().Text("Customer").Bold();
                                    left.Item().PaddingTop(28).Text("Signature: __________________________");
                                    left.Item().Text($"Name: {order.User?.FullName ?? "-"}");
                                    left.Item().Text("Date: ______________________________");
                                });

                                row.ConstantItem(20);

                                row.RelativeItem().Column(right =>
                                {
                                    right.Item().Text("Caterer Representative").Bold();
                                    right.Item().PaddingTop(28).Text("Signature: __________________________");
                                    right.Item().Text($"Caterer: {catererNames}");
                                    right.Item().Text("Date: ______________________________");
                                });
                            });
                        });
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Generated dynamically by Velsoir Le Gout | ");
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