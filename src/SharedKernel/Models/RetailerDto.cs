using System.ComponentModel.DataAnnotations;

namespace ApiGw.SharedKernel.Models
{
    public class RetailerDto
    {
        public required string RetailerCnic { get; set; }
        public required string RetailerMsisdn { get; set; }
        /// <summary>
        /// as ewp retailerid or userid
        /// </summary>
        public string? RetailerId { get; set; }
        public string? RetailerPin { get; set; }
        public string? ClientId { get; set; }
        public bool IsActive { get; set; } // 0 = false, 1 = true
        public string? ClientType { get; set; }
        public string? EwpContextName { get; set; }
        public int EwpPort { get; set; }
        public string? DeviceImei { get; set; }
        public string? ClientName { get; set; }
    }
}
