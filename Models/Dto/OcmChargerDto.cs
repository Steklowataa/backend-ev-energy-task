namespace backend.Models.Dto;

public class OcmChargerDto
{
    public int ID { get; set; }

    public OcmAddressInfo? AddressInfo { get; set; }

    public List<OcmConnection>? Connections { get; set; }
}

public class OcmAddressInfo
{
    public string? Title { get; set; }
    public string? AddressLine1 { get; set; }
    public string? Town { get; set; }
    public string? StateOrProvince { get; set; }

    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

public class OcmConnection
{
    public double? PowerKW { get; set; }
}