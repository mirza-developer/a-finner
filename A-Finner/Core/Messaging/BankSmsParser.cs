using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using A_Finner.Core.Models;
using A_Finner.Core.Text;

namespace A_Finner.Core.Messaging;

/// <summary>
/// Turns bank SMS into transactions. To support a new bank: recognise its sender in
/// <see cref="BankOf"/>, add a parse method, and add samples in its real format, with made-up personal values, to the tests.
/// </summary>
public static partial class BankSmsParser
{
    private static readonly TimeSpan Tehran = new(3, 30, 0); // Iran has had no DST since 2022.

    public static string? BankOf(string sender)
    {
        var latin = PersianText.ToLatinDigits(sender);
        var letters = new string(latin.Where(char.IsLetter).ToArray()).ToLowerInvariant();
        if (letters == "bankmellat") return Banks.Mellat;
        if (letters.Length > 0) return null;

        var digits = new string(latin.Where(char.IsAsciiDigit).ToArray());
        // 0999 998 7641, +98 999 998 7641 and 0098... are the same sender.
        return digits is "09999987641" or "989999987641" or "00989999987641" or "9999987641" ? Banks.Blu : null;
    }

    /// <summary>Null for other senders and for messages that are not a known transaction format.</summary>
    public static SmsTransaction? Parse(SmsMessage sms)
    {
        var text = Normalize(sms.Body);
        return BankOf(sms.Sender) switch
        {
            Banks.Blu => ParseBlu(text, sms.ReceivedAt),
            Banks.Mellat => ParseMellat(text, sms.ReceivedAt),
            _ => null,
        };
    }

    private static SmsTransaction? ParseBlu(string text, DateTimeOffset received)
    {
        var lines = text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 3 || lines[0] != "بلو") return null;
        TransactionKind? kind = lines[1] switch
        {
            "واریز پول" => TransactionKind.Deposit,
            "برداشت پول" => TransactionKind.Withdrawal,
            "برگشت پول" => TransactionKind.Cashback,
            _ => null,
        };
        var amount = BluAmount().Match(text);
        var balance = BluBalance().Match(text);
        if (kind is null || !amount.Success || !balance.Success) return null;

        var date = BluDate().Match(text);
        var time = Time().Match(text);
        var merchant = Merchant().Match(text);
        return Create(Banks.Blu, null, kind.Value, amount.Groups[1].Value, balance.Groups[1].Value,
            date.Success && time.Success
                ? ToInstant(date.Groups[1].Value, date.Groups[2].Value, date.Groups[3].Value,
                    time.Groups[1].Value, time.Groups[2].Value)
                : null,
            received, merchant.Success ? merchant.Groups[1].Value.Trim() : null);
    }

    private static SmsTransaction? ParseMellat(string text, DateTimeOffset received)
    {
        var account = MellatAccount().Match(text);
        var amount = MellatAmount().Match(text);
        var balance = MellatBalance().Match(text);
        if (!account.Success || !amount.Success || !balance.Success) return null;

        var d = MellatDate().Match(text);
        return Create(Banks.Mellat, account.Groups[1].Value,
            amount.Groups[1].Value == "واریز" ? TransactionKind.Deposit : TransactionKind.Withdrawal,
            amount.Groups[2].Value, balance.Groups[1].Value,
            d.Success
                ? ToInstant("14" + d.Groups[1].Value, d.Groups[2].Value, d.Groups[3].Value,
                    d.Groups[4].Value, d.Groups[5].Value)
                : null,
            received, null);
    }

    private static SmsTransaction? Create(string bank, string? number, TransactionKind kind, string amountText,
        string balanceText, DateTimeOffset? occurred, DateTimeOffset received, string? merchant)
    {
        const NumberStyles style = NumberStyles.AllowThousands | NumberStyles.AllowLeadingSign;
        if (!long.TryParse(amountText, style, CultureInfo.InvariantCulture, out var amount)
            || !long.TryParse(balanceText, style, CultureInfo.InvariantCulture, out var balance))
            return null;

        var at = (occurred ?? received).ToUnixTimeSeconds();
        // Stable id: reading the same message again never duplicates history.
        var id = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes($"{bank}|{number}|{kind}|{amount}|{balance}|{at}")));
        return new SmsTransaction(id, bank, number, kind, amount, balance, at,
            received.ToUnixTimeSeconds(), merchant);
    }

    private static DateTimeOffset? ToInstant(string y, string m, string d, string hour, string minute)
    {
        try
        {
            static int N(string s) => int.Parse(s, CultureInfo.InvariantCulture);
            var local = new PersianCalendar().ToDateTime(N(y), N(m), N(d), N(hour), N(minute), 0, 0);
            return new DateTimeOffset(local, Tehran);
        }
        catch (ArgumentOutOfRangeException) { return null; }
    }

    /// <summary>Shamsi date and time in Tehran, with Persian digits.</summary>
    public static string FormatDate(long unixSeconds)
    {
        var t = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToOffset(Tehran).DateTime;
        var c = new PersianCalendar();
        return PersianText.ToPersianDigits(
            $"{c.GetYear(t)}/{c.GetMonth(t):00}/{c.GetDayOfMonth(t):00}، {t.Hour:00}:{t.Minute:00}");
    }

    private static string Normalize(string body)
    {
        var sb = new StringBuilder();
        foreach (var c in PersianText.ToLatinDigits(body))
        {
            // Drop invisible direction marks; unify Arabic letter forms and separators.
            if (c is '\u200e' or '\u200f' or '\r' or (>= '\u202a' and <= '\u202e') or (>= '\u2066' and <= '\u2069'))
                continue;
            sb.Append(c switch { 'ي' => 'ی', 'ك' => 'ک', '٬' => ',', _ => c });
        }
        return sb.ToString();
    }

    [GeneratedRegex(@"([0-9][0-9,]*)\s*ریال")] private static partial Regex BluAmount();
    [GeneratedRegex(@"موجودی\s*:\s*(-?[0-9][0-9,]*)\s*ریال")] private static partial Regex BluBalance();
    [GeneratedRegex(@"(1[34][0-9]{2})[./]([0-9]{1,2})[./]([0-9]{1,2})")] private static partial Regex BluDate();
    [GeneratedRegex(@"(?<![0-9:])([0-9]{1,2}):([0-9]{2})(?![0-9:])")] private static partial Regex Time();
    [GeneratedRegex(@"از خرید (.+?) به حساب")] private static partial Regex Merchant();
    [GeneratedRegex(@"^\s*حساب\s*([0-9]+)", RegexOptions.Multiline)] private static partial Regex MellatAccount();
    [GeneratedRegex(@"^\s*(واریز|برداشت)\s*([0-9][0-9,]*)", RegexOptions.Multiline)] private static partial Regex MellatAmount();
    [GeneratedRegex(@"^\s*مانده\s*(-?[0-9][0-9,]*)", RegexOptions.Multiline)] private static partial Regex MellatBalance();
    [GeneratedRegex(@"([0-9]{2})/([0-9]{2})/([0-9]{2})-([0-9]{1,2}):([0-9]{2})")] private static partial Regex MellatDate();
}
