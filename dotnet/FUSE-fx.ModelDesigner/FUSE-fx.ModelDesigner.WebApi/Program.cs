
using Microsoft.AspNetCore;
using UniversalBFF.AspSupport;

namespace FUSE_fx.ModelDesigner.WebApi {
  public partial class Program {
    public static void Main(string[] args) {
      WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

      IConfiguration config = builder.Configuration;

      builder.Services.AddControllers();
      // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
      builder.Services.AddOpenApi();

      WebApplication app = builder.Build();

      // Configure the HTTP request pipeline.
      if (app.Environment.IsDevelopment()) {
        app.MapOpenApi();
      }

      app.UseHttpsRedirection();

      app.UseAuthorization();


      app.MapControllers();

      app.SetupSpaMultiHosting((IStaticHostingRegistrarForAsp registrar) => {

        //registrar.Register(baseUrl, "app", uShellFiles);
        //registrar.SetDefaultDoc("app", "index.html", true);

        string baseUrl = config.GetValue<string>("BaseUrl", "/");

        //UShellBundleFileProvider uShellFiles = new UShellBundleFileProvider(
        //  new UShellHostingOptions {
        //    BaseUrl = baseUrl,
        //    HtmlPageTitle = "Model Designer",
        //    PortfolioUrl = baseUrl //+ "portfolio" das war fürher!
        //  }
        //);

        //registrar.Register(baseUrl, "/", uShellFiles);
        //registrar.SetDefaultDoc("/", "index.html", true);

        registrar.Register("/", "/", typeof(PortfolioService).Assembly, "FUSE_fx.ModelDesigner.WebApi.Frontend.webapp_files");
        registrar.SetDefaultDoc("/", "index.html", true);
        //moduleRegistrar.CollectAndRegisterFrontendExtensionsTo(registrar);

      });

      app.Run();
    }
  }
}
