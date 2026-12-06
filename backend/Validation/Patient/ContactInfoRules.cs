using System.Net.Mail;
using System.Text.RegularExpressions;

namespace RadiologyHis.Api.Validation.Patient;

// Contact info is free-form for staff, but it must be something we could actually
// reach the patient on: a syntactically valid email address, or a phone number.
public static class ContactInfoRules
{
    private const int MaxLength = 150;          // matches patients.contact_info VARCHAR(150)
    private const int MinPhoneLength = 7;
    private const int MaxPhoneLength = 20;
    private const int MinPhoneDigits = 7;

    public const string ErrorMessage =
        "Contact information must be a valid email address or phone number (7-20 characters, at least 7 digits).";

    private static readonly Regex PhoneCharacters = new(@"^[\d\s+\-()]+$", RegexOptions.Compiled);

    public static bool IsValid(string? contactInfo)
    {
        if (string.IsNullOrWhiteSpace(contactInfo)) return false;

        var value = contactInfo.Trim();
        if (value.Length > MaxLength) return false;

        return IsEmail(value) || IsPhone(value);
    }

    private static bool IsEmail(string value) => MailAddress.TryCreate(value, out _);

    private static bool IsPhone(string value)
    {
        if (value.Length < MinPhoneLength || value.Length > MaxPhoneLength) return false;
        if (!PhoneCharacters.IsMatch(value)) return false;
        return value.Count(char.IsDigit) >= MinPhoneDigits;
    }
}
