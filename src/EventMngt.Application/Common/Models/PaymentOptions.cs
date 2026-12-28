namespace EventMngt.Application.Common.Models;

/// <summary>
/// Offline payments (appsettings "Payments" section). There is no payment gateway: vendors pay by bank transfer or deposit,
/// upload the slip, and an admin approves it by hand.
/// </summary>
public sealed class PaymentOptions
{
    public const string Section = "Payments";

    /// <summary>Bank account shown to vendors. Leave empty until the real account is known: the site then asks vendors to contact the team.</summary>
    public string BankName { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string Branch { get; set; } = string.Empty;
    public string? SwiftCode { get; set; }
    public string Instructions { get; set; } = "Use your business name as the payment reference.";

    /// <summary>Working days (Monday to Friday) the team has to review a payment proof.</summary>
    public int ReviewWorkingDays { get; set; } = 2;

    /// <summary>Time zone the working days are counted in.</summary>
    public string TimeZone { get; set; } = "Asia/Colombo";

    /// <summary>Folder for proof files, relative to the API's content root. Must be outside wwwroot so the files are never public.</summary>
    public string ProofStoragePath { get; set; } = "App_Data/payment-proofs";

    public bool IsBankConfigured => !string.IsNullOrWhiteSpace(BankName) && !string.IsNullOrWhiteSpace(AccountNumber);
}
