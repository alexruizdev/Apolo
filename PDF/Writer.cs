using Models;
using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PDF
{
    public interface IReportWriter
    {
        public void GenerateProposal(string filename, ProposalReport report);
    }
    public interface IWriter
    {
        public void GenerateInvoice(string invoiceName, PayerSummary payer, IEnumerable<SessionLine> sessions,
            UserProfile user, string filename, string dateText, decimal irpfPercent = 0m, decimal? ivaPercent = null);
        public void GenerateTicket(string ticketName, PayerSummary payer, IEnumerable<SessionLine> sessions,
            UserProfile user, string filename, string dateText);
    }

    public class ReportWriter() : IReportWriter
    {
        private ProposalReport _report = new();

        private void ComposeHeader(IContainer container)
        {
            container.Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text("Service Proposal").FontSize(10).FontColor(Colors.Grey.Darken1);
                });

                row.ConstantItem(150).AlignRight().Column(column =>
                {
                    column.Item().Text("OFFICIAL QUOTATION").FontSize(12).Bold().FontColor(Colors.Grey.Darken2);
                    column.Item().Text($"Date: {System.DateTime.Today:dd/MM/yyyy}").FontSize(9);
                });
            });
        }

        private void ComposeContent(IContainer container)
        {
            var frequencyStr = _report.BudgetRequested.Unit == FrequencyUnit.PerWeek ? "week" : "month";
            container.PaddingTop(1, Unit.Centimetre).Column(column =>
            {
                // 1. Service Context Summary
                column.Item().Background(Colors.Grey.Lighten4).Padding(12).CornerRadius(4).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Target Service Summary").FontSize(10).Bold().FontColor(Colors.Blue.Darken2);
                        c.Item().Text(_report.ServiceName).FontSize(14).Bold();
                    });
                });

                column.Item().PaddingTop(0.5f, Unit.Centimetre);

                // 2. Twin Columns: Left (Session breakdown table) | Right (Requested Monthly total)
                column.Item().Row(row =>
                {
                    // Left: Price Per Session Table
                    row.RelativeItem(1.1f).Column(c =>
                    {
                        c.Item().PaddingBottom(6).Text("Session Cost Breakdown").FontSize(11).Bold();

                        if (_report.ShowBasePrice)
                        {
                            c.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4).Row(r => {
                                r.RelativeItem().Text("Base Price");
                                r.ConstantItem(80).Text(CurrencyHelper.Format(_report.RawBasePrice, _report.Currency)).AlignRight();
                            });
                        }

                        if (_report.ShowWeekendFee)
                        {
                            c.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4).Row(r => {
                                r.RelativeItem().Text("Weekend / Holiday Fee");
                                r.ConstantItem(80).Text($"+ {CurrencyHelper.Format(_report.WeekendFeeApplied, _report.Currency)}").AlignRight().FontColor(Colors.Orange.Darken2);
                            });
                        }

                        if (_report.ShowDurationMultiplier)
                        {
                            c.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4).Row(r => {
                                r.RelativeItem().Text("Duration Multiplier");
                                r.ConstantItem(80).Text($"× {_report.RateMultiplier} hrs").AlignRight();
                            });
                        }

                        if (_report.ShowSubtotal)
                        {
                            c.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4).Row(r => {
                                r.RelativeItem().Text("Subtotal").Bold();
                                r.ConstantItem(80).Text(CurrencyHelper.Format(_report.Subtotal, _report.Currency)).AlignRight().Bold();
                            });
                        }

                        if (_report.ShowTravelAllowance)
                        {
                            c.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4).Row(r => {
                                r.RelativeItem().Text("Travel Allowance (In-Person)");
                                r.ConstantItem(80).Text($"+ {CurrencyHelper.Format(_report.TravelAllowanceApplied, _report.Currency)}").AlignRight();
                            });
                        }

                        c.Item().Background(Colors.Green.Lighten5).Padding(6).Row(r => {
                            r.RelativeItem().Text("Final Session Cost").Bold().FontColor(Colors.Green.Darken3);
                            r.ConstantItem(80).Text(CurrencyHelper.Format(_report.PricePerSession, _report.Currency)).AlignRight().Bold().FontColor(Colors.Green.Darken3);
                        });
                    });

                    row.ConstantItem(24); // Spacer

                    // Right: Requested Monthly Highlight Card
                    row.RelativeItem(0.9f).Background(Colors.Blue.Lighten5).Padding(16).CornerRadius(6).Column(c =>
                    {
                        c.Item().Text("REQUESTED PLAN TOTAL").FontSize(10).Bold().FontColor(Colors.Blue.Darken3);
                        c.Item().PaddingTop(4).Text(CurrencyHelper.Format(_report.BudgetRequested.TotalPricePerMonth, _report.Currency)).FontSize(24).Bold().FontColor(Colors.Blue.Darken3);
                        c.Item().Text("estimated cost per month").FontSize(9).Italic().FontColor(Colors.Grey.Darken1);

                        c.Item().PaddingTop(12).BorderTop(1).BorderColor(Colors.Blue.Lighten3);
                        c.Item().PaddingTop(4).Text($"Frequency Context:").FontSize(9).Bold();
                        c.Item().Text($"{_report.BudgetRequested.Frequency} session(s) / {frequencyStr}").FontSize(10);
                        if (_report.BudgetRequested.Unit == FrequencyUnit.PerWeek)
                            c.Item().Text($"({_report.BudgetRequested.SessionsPerMonth:F1} total billable sessions/month)").FontSize(9).FontColor(Colors.Grey.Darken2);
                    });
                });

                if (_report.IncludeFrequencyScalingBudgets)
                {
                    column.Item().PaddingTop(1, Unit.Centimetre);

                    // 3. Three-Column Budget Matrix Row
                    column.Item().PaddingBottom(8).Text("Frequency Scaling Budgets").FontSize(12).Bold();
                    column.Item().Row(row =>
                    {
                        // Column Minus
                        row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(c =>
                        {
                            c.Item().Text(_report.BudgetMinus.Label).Bold().FontSize(10).FontColor(Colors.Orange.Darken3);
                            c.Item().PaddingTop(4).Text($"{CurrencyHelper.Format(_report.BudgetMinus.TotalPricePerMonth, _report.Currency)} /month").FontSize(13).Bold();
                            c.Item().Text($"{_report.BudgetMinus.Frequency} session(s) / {frequencyStr}").FontSize(9).FontColor(Colors.Grey.Darken1);
                            if (_report.BudgetRequested.Unit == FrequencyUnit.PerWeek)
                                c.Item().Text($"({_report.BudgetMinus.SessionsPerMonth:F1} total/month)").FontSize(9).FontColor(Colors.Grey.Darken1);
                        });

                        row.ConstantItem(12); // Grid margin spacing

                        // Column Requested
                        row.RelativeItem().Border(2).BorderColor(Colors.Blue.Darken1).Padding(10).Column(c =>
                        {
                            c.Item().Text("Target Setup").Bold().FontSize(10).FontColor(Colors.Blue.Darken2);
                            c.Item().PaddingTop(4).Text($"{CurrencyHelper.Format(_report.BudgetRequested.TotalPricePerMonth, _report.Currency)} /month").FontSize(13).Bold();
                            c.Item().Text($"{_report.BudgetRequested.Frequency} session(s) / {frequencyStr}").FontSize(9).FontColor(Colors.Grey.Darken1);
                            if (_report.BudgetRequested.Unit == FrequencyUnit.PerWeek)
                                c.Item().Text($"({_report.BudgetRequested.SessionsPerMonth:F1} total/month)").FontSize(9).FontColor(Colors.Grey.Darken1);
                        });

                        row.ConstantItem(12); // Grid margin spacing

                        // Column Plus
                        row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(c =>
                        {
                            c.Item().Text(_report.BudgetPlus.Label).Bold().FontSize(10).FontColor(Colors.Green.Darken3);
                            c.Item().PaddingTop(4).Text($"{CurrencyHelper.Format(_report.BudgetPlus.TotalPricePerMonth, _report.Currency)} /month").FontSize(13).Bold();
                            c.Item().Text($"{_report.BudgetPlus.Frequency} session(s) / {frequencyStr}").FontSize(9).FontColor(Colors.Grey.Darken1);
                            if (_report.BudgetRequested.Unit == FrequencyUnit.PerWeek)
                                c.Item().Text($"({_report.BudgetPlus.SessionsPerMonth:F1} total/month)").FontSize(9).FontColor(Colors.Grey.Darken1);
                        });
                    });
                }

                if (_report.IncludeAlternativeOperationalScenarios)
                {
                    column.Item().PaddingTop(1, Unit.Centimetre);

                    // 4. Alternative Operational Frameworks (Cross Modality Previews)
                    column.Item().PaddingBottom(6).Text("Alternative Operational Scenarios").FontSize(12).Bold();
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.ConstantColumn(120);
                        });

                        table.Cell().Background(Colors.Grey.Lighten4).Padding(6).Text("Alternative Operational Setup").Bold().FontSize(10);
                        table.Cell().Background(Colors.Grey.Lighten4).Padding(6).Text("Estimated Price/Month").Bold().FontSize(10).AlignRight();

                        // Row Modality Framework
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(_report.AlternativeTravel.Label);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(CurrencyHelper.Format(_report.AlternativeTravel.TotalPricePerMonth, _report.Currency)).AlignRight();

                        // Row Calendar Framework
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(_report.AlternativeFee.Label);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(CurrencyHelper.Format(_report.AlternativeFee.TotalPricePerMonth, _report.Currency)).AlignRight();
                    });
                }

                if (_report.IncludeCancellationPolicy)
                {
                    ComposeCancellationPolicy(column.Item());
                }
            });
        }

        private void ComposeFooter(IContainer container)
        {
            container.BorderTop(1).BorderColor(Colors.Grey.Lighten2).PaddingTop(8).Row(row =>
            {
                row.RelativeItem().Text("This budget proposal is valid for 30 days from date of issue.")
                    .FontSize(8).Italic().FontColor(Colors.Grey.Darken1);
                row.ConstantItem(100).AlignRight().Text(x =>
                {
                    x.CurrentPageNumber();
                    x.Span(" / ");
                    x.TotalPages();
                });
            });
        }

        private void ComposeCancellationPolicy(IContainer container)
        {
            var hasTitle = !string.IsNullOrWhiteSpace(_report.CancellationPolicyTitle);
            var items = _report.CancellationPolicyItems;
            var hasItems = items != null && items.Count > 0;

            if (!hasTitle && !hasItems)
                return;

            container.PaddingTop(1, Unit.Centimetre).Column(column =>
            {
                if (hasTitle)
                {
                    column.Item().Text(_report.CancellationPolicyTitle).FontSize(12).Bold().FontColor(Colors.Blue.Darken2);
                    column.Item().PaddingTop(5).BorderTop(1).BorderColor(Colors.Grey.Lighten2);
                }

                if (hasItems && items != null)
                {
                    foreach (var item in items)
                    {
                        if (!string.IsNullOrWhiteSpace(item.Subtitle))
                        {
                            column.Item().PaddingTop(10).Text(item.Subtitle).FontSize(10).Bold();
                        }

                        if (!string.IsNullOrWhiteSpace(item.Content))
                        {
                            var topPadding = string.IsNullOrWhiteSpace(item.Subtitle) ? 10 : 0;
                            if (topPadding > 0)
                            {
                                column.Item().PaddingTop(topPadding).Text(item.Content).FontSize(9);
                            }
                            else
                            {
                                column.Item().Text(item.Content).FontSize(9);
                            }
                        }

                        if (!string.IsNullOrWhiteSpace(item.Note))
                        {
                            column.Item().PaddingTop(6).Text(item.Note).FontSize(9).Italic();
                        }
                    }
                }
            });
        }

        public void GenerateProposal(string filename, ProposalReport report)
        {
            _report = report;
            QuestPDF.Settings.License = LicenseType.Community;

            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(11).FontColor(Colors.Grey.Darken3));

                    page.Header().Element(ComposeHeader);
                    page.Content().Element(ComposeContent);
                    page.Footer().Element(ComposeFooter);
                });
            });
            doc.GeneratePdf(filename);
        }
    }
    public class Writer(IStringLocalizer loc) : IWriter
    {
        public static (decimal SubTotal, decimal IvaAmount, decimal IrpfAmount, decimal Total) CalculateInvoiceTotals(
            decimal subTotal, decimal ivaPercent, decimal irpfPercent)
        {
            decimal ivaAmount = Math.Round(subTotal * ivaPercent / 100m, 2, MidpointRounding.AwayFromZero);
            decimal irpfAmount = irpfPercent > 0
                ? Math.Round(subTotal * irpfPercent / 100m, 2, MidpointRounding.AwayFromZero)
                : 0m;
            decimal total = subTotal + ivaAmount - irpfAmount;
            return (subTotal, ivaAmount, irpfAmount, total);
        }

        public void GenerateInvoice(string invoiceName, PayerSummary payer, IEnumerable<SessionLine> sessions, 
            UserProfile user, string filename, string dateText, decimal irpfPercent = 0m, decimal? ivaPercent = null)
        {
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

            var culture = CurrencyHelper.GetNumberFormat(user.Currency);

            var list = sessions.ToArray();
            decimal effectiveIvaPercent = ivaPercent ?? user.IvaPercent;
            var (subTotal, ivaAmount, irpfAmount, total) = CalculateInvoiceTotals(
                list.Sum(l => l.FinalPrice),
                effectiveIvaPercent,
                irpfPercent);

            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(50);
                    page.DefaultTextStyle(x => x.FontSize(11));


                    page.Header().PaddingBottom(20).Row(row =>
                    {
                        row.RelativeItem().Text("INVOICE").SemiBold().FontSize(24).FontColor(Colors.Blue.Medium);

                        row.ConstantItem(220).Column(col =>
                        {
                            col.Item().AlignRight().Text($"Date: {dateText}");
                            col.Item().AlignRight().Text($"Invoice: {invoiceName}").SemiBold();
                        });
                    });

                    page.Content().Column(col =>
                    {
                        // User & payer blocks
                        col.Item().Row(r =>
                        {
                            r.RelativeItem().Border(1).Padding(8).Column(c =>
                            {
                                c.Item().Text("From").SemiBold();
                                c.Item().Text(user.FullName);
                                c.Item().Text(user.Address);
                                c.Item().Text($"{user.ZipCode} {user.City}");
                                c.Item().Text($"Phone: {user.Phone}");
                                c.Item().Text($"CIF: {user.TaxId}");
                                c.Item().Text(user.Email);
                            });

                            r.ConstantItem(16); // spacer

                            r.RelativeItem().Border(1).Padding(8).Column(c =>
                            {
                                c.Item().Text("Invoice to:").SemiBold();
                                c.Item().Text(payer.Name);
                                if (!string.IsNullOrWhiteSpace(payer.Address))
                                    c.Item().Text(payer.Address);
                                if (!string.IsNullOrWhiteSpace(payer.Zip) || !string.IsNullOrWhiteSpace(payer.City))
                                    c.Item().Text($"{payer.Zip} {payer.City}".Trim());
                                if (!string.IsNullOrWhiteSpace(payer.TaxId))
                                    c.Item().Text($"CIF/NIF: {payer.TaxId}");
                            });
                        });

                        col.Item().Height(15);

                        // Sessions table
                        if (user.ShowInvoiceDateColumn || user.ShowInvoiceConceptColumn || user.ShowInvoiceStudentColumn || user.ShowInvoiceDurationColumn || user.ShowInvoicePriceColumn)
                        {
                            col.Item().Table(t =>
                            {
                                t.ColumnsDefinition(c =>
                                {
                                    if (user.ShowInvoiceDateColumn) c.ConstantColumn(85); // Date
                                    if (user.ShowInvoiceConceptColumn) c.RelativeColumn(); // Session
                                    if (user.ShowInvoiceStudentColumn) c.RelativeColumn(); // Student
                                    if (user.ShowInvoiceDurationColumn) c.ConstantColumn(70); // Duration
                                    if (user.ShowInvoicePriceColumn) c.ConstantColumn(95); // Price
                                });

                                string sessionHeader = string.IsNullOrWhiteSpace(user.SessionTerm) ? loc.Get("Invoice/Session") : user.SessionTerm;
                                string studentHeader = string.IsNullOrWhiteSpace(user.StudentTerm) ? loc.Get("Invoice/Student") : user.StudentTerm;

                                t.Header(h =>
                                {
                                    if (user.ShowInvoiceDateColumn) h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(loc.Get("Invoice/Date")).SemiBold();
                                    if (user.ShowInvoiceConceptColumn) h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(sessionHeader).SemiBold();
                                    if (user.ShowInvoiceStudentColumn) h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(studentHeader).SemiBold();
                                    if (user.ShowInvoiceDurationColumn) h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(loc.Get("Invoice/Duration")).SemiBold();
                                    if (user.ShowInvoicePriceColumn) h.Cell().AlignRight().Background(Colors.Grey.Lighten3).Padding(5).Text(loc.Get("Invoice/Price")).SemiBold();
                                });

                                foreach (var l in list)
                                {
                                    if (user.ShowInvoiceDateColumn) t.Cell().PaddingVertical(4).Text(l.Date.ToString("dd-MM-yyyy"));
                                    if (user.ShowInvoiceConceptColumn)
                                    {
                                        t.Cell().PaddingVertical(4).Column(c =>
                                        {
                                            c.Item().Text(l.Name);
                                            if (l.IsLateCancellation)
                                                c.Item().Text(loc.Get("Invoice/LateCancellation")).FontSize(9).Italic().FontColor(Colors.Grey.Darken1);
                                        });
                                    }
                                    if (user.ShowInvoiceStudentColumn) t.Cell().PaddingVertical(4).Text(l.StudentName);
                                    if (user.ShowInvoiceDurationColumn) t.Cell().PaddingVertical(4).Text(l.DurationMinutes.HasValue ? $"{l.DurationMinutes.Value} min" : "-");
                                    if (user.ShowInvoicePriceColumn) t.Cell().PaddingVertical(4).AlignRight().Text(l.FinalPrice.ToString("C", culture));
                                }

                            });

                            col.Item().Height(15);
                        }

                        // Totals
                        col.Item().Row(r =>
                        {
                            r.RelativeItem(); // left empty

                            r.ConstantItem(260).Table(t =>
                            {
                                t.ColumnsDefinition(c =>
                                {
                                    c.RelativeColumn();
                                    c.ConstantColumn(110);
                                });

                                t.Cell().AlignRight().Text($"SUBTOTAL:");
                                t.Cell().AlignRight().Text(subTotal.ToString("C", culture));
                                t.Cell().AlignRight().Text(user.ShowIvaDisclaimer && effectiveIvaPercent == 0 ? "IVA*:" : "IVA:");
                                t.Cell().AlignRight().Text($"{effectiveIvaPercent:0}%");
                                t.Cell().AlignRight().Text($"IVA amount:");
                                t.Cell().AlignRight().Text(ivaAmount.ToString("C", culture));
                                if (irpfPercent > 0)
                                {
                                    t.Cell().AlignRight().Text($"IRPF:");
                                    t.Cell().AlignRight().Text($"{irpfPercent:0}%");
                                    t.Cell().AlignRight().Text($"IRPF amount:");
                                    t.Cell().AlignRight().Text((-irpfAmount).ToString("C", culture));
                                }
                                t.Cell().AlignRight().PaddingBottom(8).Text($"TOTAL:").SemiBold();
                                t.Cell().AlignRight().Text(total.ToString("C", culture)).SemiBold();
                            });
                        });

                        col.Item().Height(15);

                        if (user.ShowIvaDisclaimer && effectiveIvaPercent == 0)
                        {
                            col.Item().Text("*Factura exenta de IVA Artículo 20 Uno 10º de la Ley 37/1992 de 28 de diciembre del Impuesto sobre el Valor Añadido.")
                            .Italic().FontSize(10);
                        }

                        col.Item().Height(20);

                        col.Item().Border(1).Padding(8).Column(c =>
                        {
                            c.Item().Text("Payment").SemiBold();
                            c.Item().Text($"Bank transfer to: {user.FullName}");
                            c.Item().Text(user.BankName);
                            c.Item().Text(user.BankAccount);
                        });

                    });

                    page.Footer().PaddingTop(20).AlignCenter().Text($"In case of any clarification, please contact {user.Email}")
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
                });
            });

            doc.GeneratePdf(filename);
        }

        public void GenerateTicket(string ticketName, PayerSummary payer, IEnumerable<SessionLine> sessions,
            UserProfile user, string filename, string dateText)
        {
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

            var culture = CurrencyHelper.GetNumberFormat(user.Currency);

            var list = sessions.ToArray();
            decimal total = list.Sum(l => l.FinalPrice); // No taxes, just the direct sum

            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.ContinuousSize(PageSizes.A4.Width);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().PaddingBottom(20).Row(row =>
                    {
                        row.ConstantItem(180).Column(col =>
                        {
                            col.Item().AlignRight().Text($"Date: {dateText}");
                        });
                    });

                    page.Content().Column(col =>
                    {
                        // Simplified Payer block (No 'From' section)
                        col.Item().Padding(8).Column(c =>
                        {
                            c.Item().Text("Class list").SemiBold();
                        });

                        col.Item().Height(15);

                        // Sessions table
                        if (user.ShowTicketDateColumn || user.ShowTicketConceptColumn || user.ShowTicketStudentColumn || user.ShowTicketDurationColumn || user.ShowTicketPriceColumn)
                        {
                            col.Item().Table(t =>
                            {
                                t.ColumnsDefinition(c =>
                                {
                                    if (user.ShowTicketDateColumn) c.ConstantColumn(90); // Date
                                    if (user.ShowTicketConceptColumn) c.RelativeColumn(2); // Session - more space
                                    if (user.ShowTicketStudentColumn) c.RelativeColumn(1.5f); // Student - good space
                                    if (user.ShowTicketDurationColumn) c.ConstantColumn(70); // Duration
                                    if (user.ShowTicketPriceColumn) c.ConstantColumn(85); // Price
                                });

                                string sessionHeader = string.IsNullOrWhiteSpace(user.SessionTerm) ? loc.Get("Invoice/Session") : user.SessionTerm;
                                string studentHeader = string.IsNullOrWhiteSpace(user.StudentTerm) ? loc.Get("Invoice/Student") : user.StudentTerm;

                                t.Header(h =>
                                {
                                    if (user.ShowTicketDateColumn) h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(loc.Get("Invoice/Date")).SemiBold();
                                    if (user.ShowTicketConceptColumn) h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(sessionHeader).SemiBold();
                                    if (user.ShowTicketStudentColumn) h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(studentHeader).SemiBold();
                                    if (user.ShowTicketDurationColumn) h.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(loc.Get("Invoice/Duration")).SemiBold();
                                    if (user.ShowTicketPriceColumn) h.Cell().AlignRight().Background(Colors.Grey.Lighten3).Padding(5).Text(loc.Get("Invoice/Price")).SemiBold();
                                });

                                foreach (var l in list)
                                {
                                    if (user.ShowTicketDateColumn) t.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(6).PaddingHorizontal(5).Text(l.Date.ToString("dd-MM-yyyy"));
                                    if (user.ShowTicketConceptColumn)
                                    {
                                        t.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(6).PaddingHorizontal(5).Column(c =>
                                        {
                                            c.Item().Text(l.Name);
                                            if (l.IsLateCancellation)
                                                c.Item().Text(loc.Get("Invoice/LateCancellation")).FontSize(9).Italic().FontColor(Colors.Grey.Darken1);
                                        });
                                    }
                                    if (user.ShowTicketStudentColumn) t.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(6).PaddingHorizontal(5).Text(l.StudentName);
                                    if (user.ShowTicketDurationColumn) t.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(6).PaddingHorizontal(5).Text(l.DurationMinutes.HasValue ? $"{l.DurationMinutes.Value} min" : "-");
                                    if (user.ShowTicketPriceColumn) t.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(6).PaddingHorizontal(5).AlignRight().Text(l.FinalPrice.ToString("C", culture));
                                }
                            });

                            col.Item().Height(20);
                        }

                        // Totals
                        col.Item().Row(r =>
                        {
                            r.RelativeItem(); // left empty

                            r.ConstantItem(220).Background(Colors.Grey.Lighten4).Padding(12).Table(t =>
                            {
                                t.ColumnsDefinition(c =>
                                {
                                    c.RelativeColumn();
                                    c.ConstantColumn(110);
                                });

                                t.Cell().AlignRight().Text($"TOTAL:").SemiBold().FontSize(15);
                                t.Cell().AlignRight().Text(total.ToString("C", culture)).SemiBold().FontSize(15).FontColor(Colors.Blue.Darken2);
                            });
                        });
                    });
                });
            });

            doc.GeneratePdf(filename);
        }

    }
}
