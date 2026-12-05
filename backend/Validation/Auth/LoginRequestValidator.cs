using System.Net.Mail;
using RadiologyHis.Api.DTOs.Auth;

namespace RadiologyHis.Api.Validation.Auth;

// Checks the login request BEFORE touching the database.
// Returns field name -> error message. Empty dictionary = valid.
public static class LoginRequestValidator
{
    public static Dictionary<string, string> Validate(LoginRequestDto? dto)
    {
        var errors = new Dictionary<string, string>();

        if (dto is null)
        {
            errors["email"] = "Email is required.";
            errors["password"] = "Password is required.";
            return errors;
        }

        if (string.IsNullOrWhiteSpace(dto.Email))
            errors["email"] = "Email is required.";
        else if (!MailAddress.TryCreate(dto.Email.Trim(), out _))
            errors["email"] = "Enter a valid email address.";

        if (string.IsNullOrWhiteSpace(dto.Password))
            errors["password"] = "Password is required.";

        return errors;
    }
}