namespace CampusX.Models;

// Eligibility proves mailbox ownership on an approved domain, not current enrollment.
public static class StudentUniversities
{
    public const string Cairo = "Cairo University";
    public sealed record UniversityEntry(string Name, bool Selectable, params string[] Domains)
    {
        public bool VerificationSupported => Domains.Length > 0;
    }
    public static IReadOnlyList<UniversityEntry> Registry { get; } = Array.AsReadOnly(new[]
    {
        new UniversityEntry(Cairo, true, "stud.cu.edu.eg"),
        new UniversityEntry("Ain Shams University", true, "eng.asu.edu.eg", "med.asu.edu.eg"),
        new UniversityEntry("Helwan University", true, "pem.helwan.edu.eg"),
        new UniversityEntry("Alexandria University", false)
    });
    public static bool IsSelectable(string? name) => Registry.Any(entry => entry.Name == name && entry.Selectable);
    public static bool SupportsVerification(string? name) => Registry.Any(entry => entry.Name == name && entry.VerificationSupported);
    public static bool MatchesApprovedEmail(string? university, string? email) =>
        GetUniversityForEmail(email) is string match && match == university;
    public static string? GetUniversityForEmail(string? email)
    {
        var normalized = NormalizeEmail(email);
        if (normalized.Length > 256 || !System.Text.RegularExpressions.Regex.IsMatch(normalized,
            @"\A[a-z0-9!#$%&'*+/=?^_`{|}~-]+(?:\.[a-z0-9!#$%&'*+/=?^_`{|}~-]+)*@[a-z0-9.-]+\z"))
            return null;
        var domain = normalized[(normalized.IndexOf('@') + 1)..];
        return Registry.FirstOrDefault(entry => entry.Selectable && entry.Domains.Contains(domain, StringComparer.Ordinal))?.Name;
    }
    public static string DomainGuidance => string.Join("; ", Registry.Where(entry => entry.VerificationSupported)
        .Select(entry => entry.Name + ": " + string.Join(", ", entry.Domains)));
    public const string ClaimType = "campusx:university";
    public static IReadOnlyList<string> Names { get; } = Array.AsReadOnly(new[]
    {
        "Cairo University", "Ain Shams University", "Alexandria University", "Helwan University"
    });

    public static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    internal static bool HasVerifiedEmail(string? email, string? verifiedEmail, bool confirmed) =>
        confirmed && GetUniversityForEmail(email) != null && verifiedEmail == NormalizeEmail(email);
}
