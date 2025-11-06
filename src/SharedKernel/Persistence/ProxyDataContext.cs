using Microsoft.EntityFrameworkCore;

namespace ApiGw.SharedKernel.Persistence
{
    public class ProxyDataContext : DbContext
    {
        public ProxyDataContext(DbContextOptions<ProxyDataContext> options)
            : base(options)
        {
        }        
    }
}
