namespace CEARCS.Domain.Entities;

public class MatricRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string MatricNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Faculty { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Level { get; set; } = string.Empty;
    public bool IsUsed { get; set; } = false;
}
