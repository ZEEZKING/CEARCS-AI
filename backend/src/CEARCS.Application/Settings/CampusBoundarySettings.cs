namespace CEARCS.Application.Settings;

public class CampusBoundarySettings
{
    public const string SectionName = "CampusBoundary";

    public double CenterLatitude { get; init; }
    public double CenterLongitude { get; init; }
    public double RadiusMeters { get; init; } = 500;
}
