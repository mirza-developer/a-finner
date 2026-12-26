using A_Finner.Core.Models;

namespace A_Finner.Features.Accounts;

/// <summary>What one list row shows. Replaced, not mutated, so the list redraws only that row.</summary>
internal sealed record HistoryRow(SmsTransaction Transaction, TransactionNote? Note, bool Selected = false);
