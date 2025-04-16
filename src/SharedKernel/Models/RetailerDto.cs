using System.ComponentModel.DataAnnotations;

namespace ApiGw.SharedKernel.Models
{
    public class RetailerDto
    {
        public string RetailerCnic { get; set; }
        public string RetailerMsisdn { get; set; }
        /// <summary>
        /// as ewp retailerid or userid
        /// </summary>
        public string RetailerId { get; set; }
        public string RetailerPin { get; set; }
        public string ClientId { get; set; }
        public bool IsActive { get; set; } // 0 = false, 1 = true
    }
}
