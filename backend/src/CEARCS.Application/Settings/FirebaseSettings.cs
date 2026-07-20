namespace CEARCS.Application.Settings;

public class FirebaseSettings
{
    public const string SectionName = "Firebase";

    public string ProjectId { get; init; } = string.Empty;

    public string CredentialsPath { get; init; } = "firebase-adminsdk.json";
}
