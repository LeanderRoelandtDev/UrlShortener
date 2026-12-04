using UrlShortener.Core;
using UrlShortener.Infrastructure;
using UrlShortener.Caching;

namespace UrlShortener.Api.Installers
{
    public static class ProjectDependenciesInstaller
    {
        public static WebApplicationBuilder InstallProjectDependencies(this WebApplicationBuilder builder)
        {
            var services = builder.Services;

            //Depency injection of services per project
            services.AddCore();
            services.AddInfrastructure(builder.Configuration);
            services.AddCaching(builder.Configuration);

            return builder;
        }
    }
}