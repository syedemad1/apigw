namespace ApiGw.SharedKernel
{
    public class ProxyConfiguration
    {
        public const string SectionName = "ProxyConfiguration";
        public int RequestLifetime { get; set; } = 5;
        public int NonceLifetime { get; set; } = 5;
    }
}
