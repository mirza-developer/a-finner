namespace A_Finner.Core.Models;

public sealed record UserProfile(string Name, int Age);

/// <summary>Amounts are whole toman stored as long. Never use floating point for money.</summary>
public sealed record BankAccount(string Id, string BankName, string Title, long InitialBalanceToman);
