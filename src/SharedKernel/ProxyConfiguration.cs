namespace ApiGw.SharedKernel
{
    public class ProxyConfiguration
    {
        public const string SectionName = "ProxyConfiguration";
        public int RequestMaxAgeSeconds { get; set; } = 6000;
        public int NonceLifetimeMinutes { get; set; } = 5;
        public bool ValidateRequest {  get; set; } = false;
    }
}
