using WebCustomerIdentity.Areas.Identity;

[assembly: HostingStartup(typeof(IdentityHostingStartup))]
namespace WebCustomerIdentity.Areas.Identity
{
    public class IdentityHostingStartup : IHostingStartup
    {
        public void Configure(IWebHostBuilder builder)
        {
            builder.ConfigureServices((context, services) =>
            {
            });
        }
    }
}
