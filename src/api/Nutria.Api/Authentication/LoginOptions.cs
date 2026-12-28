namespace Nutria.Api.Authentication;

public class LoginOptions
{
    public const string SectionName = "Login";

    public string GoogleClientId { get; set; } = string.Empty;
    public string GoogleClientSecret { get; set; } = string.Empty;
}
