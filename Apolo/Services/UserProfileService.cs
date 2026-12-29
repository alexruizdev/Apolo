using Microsoft.Windows.Storage;
using Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Apolo.Services
{
    public sealed class UserProfileService : IUserProfileService
    {
        private readonly ApplicationDataContainer _ls = ApplicationData.GetDefault().LocalSettings;
        private UserProfile? _cachedProfile;

        public UserProfile CurrentProfile => _cachedProfile ??= LoadProfileFromSettings();

        public Task<UserProfile> LoadProfileAsync()
        {
            _cachedProfile = LoadProfileFromSettings();
            return Task.FromResult(_cachedProfile);
        }

        private UserProfile LoadProfileFromSettings()
        {
            // Load from local settings or file
            var v = _ls.Values;
            var policyItemsJson = v[nameof(UserProfile.ProposalCancellationPolicyItems)] as string;
            List<PolicySectionItem>? policyItems = null;
            if (!string.IsNullOrWhiteSpace(policyItemsJson))
            {
                try
                {
                    policyItems = System.Text.Json.JsonSerializer.Deserialize<List<PolicySectionItem>>(policyItemsJson);
                }
                catch
                {
                    // Fallback to defaults if deserialization fails
                }
            }

            var p = new UserProfile
            {
                FullName = v[nameof(UserProfile.FullName)] as string ?? "",
                Address = v[nameof(UserProfile.Address)]  as string ?? "",
                Email = v[nameof(UserProfile.Email)] as string ?? "",
                ZipCode = v[nameof(UserProfile.ZipCode)] as string ?? "",
                City = v[nameof(UserProfile.City)] as string ?? "",
                Phone = v[nameof(UserProfile.Phone)] as string ?? "",
                TaxId = v[nameof(UserProfile.TaxId)] as string ?? "",
                BankName = v[nameof(UserProfile.BankName)] as string ?? "",
                BankAccount = v[nameof(UserProfile.BankAccount)] as string ?? "",
                IvaPercent = GetDecimal(v[nameof(UserProfile.IvaPercent)], 0m),
                IrpfPercent = GetDecimal(v[nameof(UserProfile.IrpfPercent)], 0m),
                TravelAllowance = GetDecimal(v[nameof(UserProfile.TravelAllowance)], 0m),
                WeekendFee = GetDecimal(v[nameof(UserProfile.WeekendFee)], 0m),
                BillingFolder = v[nameof(UserProfile.BillingFolder)] as string ?? "",
                BackupFolder = v[nameof(UserProfile.BackupFolder)] as string ?? "",
                Language = v[nameof(UserProfile.Language)] as string ?? "",
                GenerateTicketWithInvoice = v[nameof(UserProfile.GenerateTicketWithInvoice)] as bool? ?? false,
                DeveloperMode = v[nameof(UserProfile.DeveloperMode)] as bool? ?? false,
                ShowIvaDisclaimer = v[nameof(UserProfile.ShowIvaDisclaimer)] as bool? ?? false,
                ShowProposalCancellationPolicy = v[nameof(UserProfile.ShowProposalCancellationPolicy)] as bool? ?? true,
                ProposalCancellationPolicyTitle = v[nameof(UserProfile.ProposalCancellationPolicyTitle)] as string ?? string.Empty,
                ProposalCancellationPolicyItems = policyItems ?? [],
                SessionTerm = v[nameof(UserProfile.SessionTerm)] as string ?? "",
                ClientTerm = v[nameof(UserProfile.ClientTerm)] as string ?? "",
                ShowInvoiceDateColumn = v[nameof(UserProfile.ShowInvoiceDateColumn)] as bool? ?? true,
                ShowInvoiceConceptColumn = v[nameof(UserProfile.ShowInvoiceConceptColumn)] as bool? ?? true,
                ShowInvoiceClientColumn = v[nameof(UserProfile.ShowInvoiceClientColumn)] as bool? ?? true,
                ShowInvoiceDurationColumn = v[nameof(UserProfile.ShowInvoiceDurationColumn)] as bool? ?? true,
                ShowInvoicePriceColumn = v[nameof(UserProfile.ShowInvoicePriceColumn)] as bool? ?? true,
                ShowTicketDateColumn = v[nameof(UserProfile.ShowTicketDateColumn)] as bool? ?? true,
                ShowTicketConceptColumn = v[nameof(UserProfile.ShowTicketConceptColumn)] as bool? ?? true,
                ShowTicketClientColumn = v[nameof(UserProfile.ShowTicketClientColumn)] as bool? ?? true,
                ShowTicketDurationColumn = v[nameof(UserProfile.ShowTicketDurationColumn)] as bool? ?? true,
                ShowTicketPriceColumn = v[nameof(UserProfile.ShowTicketPriceColumn)] as bool? ?? true,
                PriceRounding = GetDecimal(v[nameof(UserProfile.PriceRounding)], 0.5m),
                Currency = CurrencyHelper.NormalizeCode(v[nameof(UserProfile.Currency)] as string),
                UnpaidNotificationMonths = GetInt(v[nameof(UserProfile.UnpaidNotificationMonths)], 0)
            };

            return p;
        }

        public Task SaveAsync(UserProfile profile)
        {
            var v = _ls.Values;
            v[nameof(UserProfile.FullName)]  = profile.FullName;
            v[nameof(UserProfile.Address)] = profile.Address;
            v[nameof(UserProfile.Email)] = profile.Email;
            v[nameof(UserProfile.ZipCode)] = profile.ZipCode;
            v[nameof(UserProfile.City)] = profile.City;
            v[nameof(UserProfile.Phone)] = profile.Phone;
            v[nameof(UserProfile.TaxId)] = profile.TaxId;
            v[nameof(UserProfile.BankName)] = profile.BankName;
            v[nameof(UserProfile.BankAccount)] = profile.BankAccount;
            v[nameof(UserProfile.IvaPercent)] = (double)profile.IvaPercent;
            v[nameof(UserProfile.IrpfPercent)] = (double)profile.IrpfPercent;
            v[nameof(UserProfile.TravelAllowance)] = (double)profile.TravelAllowance;
            v[nameof(UserProfile.WeekendFee)] = (double)profile.WeekendFee;
            v[nameof(UserProfile.BillingFolder)] = profile.BillingFolder;
            v[nameof(UserProfile.BackupFolder)] = profile.BackupFolder;
            v[nameof(UserProfile.Language)] = profile.Language;
            v[nameof(UserProfile.GenerateTicketWithInvoice)] = profile.GenerateTicketWithInvoice;
            v[nameof(UserProfile.DeveloperMode)] = profile.DeveloperMode;
            v[nameof(UserProfile.ShowIvaDisclaimer)] = profile.ShowIvaDisclaimer;
            v[nameof(UserProfile.ShowProposalCancellationPolicy)] = profile.ShowProposalCancellationPolicy;
            v[nameof(UserProfile.ProposalCancellationPolicyTitle)] = profile.ProposalCancellationPolicyTitle ?? string.Empty;
            v[nameof(UserProfile.ProposalCancellationPolicyItems)] = System.Text.Json.JsonSerializer.Serialize(profile.ProposalCancellationPolicyItems ?? []);
            v[nameof(UserProfile.SessionTerm)] = profile.SessionTerm;
            v[nameof(UserProfile.ClientTerm)] = profile.ClientTerm;
            v[nameof(UserProfile.ShowInvoiceDateColumn)] = profile.ShowInvoiceDateColumn;
            v[nameof(UserProfile.ShowInvoiceConceptColumn)] = profile.ShowInvoiceConceptColumn;
            v[nameof(UserProfile.ShowInvoiceClientColumn)] = profile.ShowInvoiceClientColumn;
            v[nameof(UserProfile.ShowInvoiceDurationColumn)] = profile.ShowInvoiceDurationColumn;
            v[nameof(UserProfile.ShowInvoicePriceColumn)] = profile.ShowInvoicePriceColumn;
            v[nameof(UserProfile.ShowTicketDateColumn)] = profile.ShowTicketDateColumn;
            v[nameof(UserProfile.ShowTicketConceptColumn)] = profile.ShowTicketConceptColumn;
            v[nameof(UserProfile.ShowTicketClientColumn)] = profile.ShowTicketClientColumn;
            v[nameof(UserProfile.ShowTicketDurationColumn)] = profile.ShowTicketDurationColumn;
            v[nameof(UserProfile.ShowTicketPriceColumn)] = profile.ShowTicketPriceColumn;
            v[nameof(UserProfile.PriceRounding)] = (double)profile.PriceRounding;
            v[nameof(UserProfile.Currency)] = CurrencyHelper.NormalizeCode(profile.Currency);
            v[nameof(UserProfile.UnpaidNotificationMonths)] = Math.Max(0, profile.UnpaidNotificationMonths);
            _cachedProfile = profile;

            return Task.CompletedTask;
        }

        private static int GetInt(object? value, int defaultValue = 0)
        {
            return value switch
            {
                int i => Math.Max(0, i),
                long l => Math.Max(0, (int)l),
                double d when !double.IsNaN(d) && !double.IsInfinity(d) => Math.Max(0, (int)Math.Round(d)),
                _ => defaultValue
            };
        }

        private static decimal GetDecimal(object? value, decimal defaultValue = 0m)
        {
            return value switch
            {
                double d => (decimal)d,
                float f => (decimal)f,
                int i => i,
                long l => l,
                string s when decimal.TryParse(s, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsed) => parsed,
                _ => defaultValue
            };
        }

    }
}
