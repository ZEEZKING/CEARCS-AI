namespace CEARCS.Application.Services;

public interface ICampusBoundaryService
{
  
    bool IsWithinCampus(double latitude, double longitude);
}
