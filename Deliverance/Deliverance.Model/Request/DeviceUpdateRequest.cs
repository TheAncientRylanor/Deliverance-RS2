namespace Deliverance.Model.Request
{
    public class DeviceUpdateRequest
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? IpAddress { get; set; }
        public string? MacAddress { get; set; }
        public string? SubnetMask { get; set; }
        public int? OfficeId { get; set; }
        public double PositionX { get; set; }
        public double PositionY { get; set; }
        public int DeviceTypeId { get; set; }
        public string? VlanID { get; set; }
        public string? OS { get; set; }
        public string? Manufacturer { get; set; }
        public int? EnrollmentId { get; set; }
    }
}
