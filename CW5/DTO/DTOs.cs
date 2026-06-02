namespace CW5.DTOs;

public class PatientDto
{
    public string Pesel { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public int Age { get; set; }
    public bool Sex { get; set; }
}

public class CreateBedAssignmentRequest
{
    public int BedTypeId { get; set; }
    public int WardId { get; set; }
    public DateTime From { get; set; }
    public DateTime? To { get; set; }
}