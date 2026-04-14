namespace Domain;

public class Location
{
    public int Id { get; set; }
    public string Name { get; set; }
    public bool IsActive { get; set; }
}

public class LocationUpdate
{
    public int Id { get; set; }

    public bool IsActive { get; set; }
}