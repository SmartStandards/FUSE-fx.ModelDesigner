using UniversalBFF.AspSupport;
using Logging.SmartStandards;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace SchemaEditor {
  public static partial class Program {
    static partial void OnConfigureServices(IServiceCollection services, IConfiguration config) {
      services.AddControllers();
      // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
      services.AddOpenApi();
    }

    static partial void OnRunApplication(
      WebApplication app, IConfiguration config, IServiceProvider services,
      IWebHostEnvironment environment, IHostApplicationLifetime lifetime
    ) {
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

        registrar.Register("/", "/", typeof(SchemaEditor.PortfolioService).Assembly, "FUSE_fx.ModelDesigner.WebApi.Frontend.webapp_files");
        registrar.SetDefaultDoc("/", "index.html", true);
        //moduleRegistrar.CollectAndRegisterFrontendExtensionsTo(registrar);

      });

    }
  }
}
