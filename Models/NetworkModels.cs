namespace HiveMind.Models
{
    public class NetworkNode
    {
        public string DeviceName { get; set; } = string.Empty;
        public string IPAddress { get; set; } = string.Empty;
        public string MacAddress { get; set; } = string.Empty;
        public string Status { get; set; } = "Unknown";
        public bool IsOnline { get; set; }
        public bool IsSpawn { get; set; }
    }

    public class SharedResource
    {
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
    }
}
