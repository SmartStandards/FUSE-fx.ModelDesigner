using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace FUSE_fx.ModelDesigner {

  /// <summary> how a host serves the model designer (see UseModelDesigner) </summary>
  public class ModelDesignerHostingOptions {

    /// <summary> path of the designer in the host, e.g. '/modeldesigner' </summary>
    public string BasePath { get; set; } = "/modeldesigner";

    /// <summary> folder with the build of the frontend (js/schema-editor/build) </summary>
    public string FrontendFolder { get; set; } = string.Empty;

    /// <summary>
    /// only requests of this machine (loopback address, host name localhost); default true: the designer
    /// writes files of the host
    /// </summary>
    public bool OnlyLocal { get; set; } = true;
  }

  /// <summary>
  /// Hosts the model designer in an ASP.NET Core application:
  /// <code>
  ///   services.AddModelDesigner(s => { s.BaseDirectory = ...; s.SchemaName = "Inventory"; ... });
  ///   app.UseModelDesigner(o => { o.BasePath = "/modeldesigner"; o.FrontendFolder = ...; });
  /// </code>
  /// Interface below the base path (changes need the header 'X-ModelDesigner'):
  /// <code>
  ///   GET  api/model            { schemaName, file, exists, content, version, dataStoreKind, settings }
  ///   PUT  api/model            { content, version? } -> { version }   (409 when the file changed meanwhile)
  ///   POST api/generate-code    -> { files }                          (code of the saved model)
  ///   POST api/model-from-code  -> { content, version }               (model from GeneratedEntities.cs)
  /// </code>
  /// </summary>
  public static class ModelDesignerHosting {

    public static IServiceCollection AddModelDesigner(this IServiceCollection services, Action<ModelDesignerSettings> configure) {
      ModelDesignerSettings settings = new ModelDesignerSettings();
      configure?.Invoke(settings);
      services.AddSingleton(settings);
      services.AddSingleton(new ModelDesignerService(settings));
      return services;
    }

    public static IApplicationBuilder UseModelDesigner(this IApplicationBuilder app, Action<ModelDesignerHostingOptions> configure = null) {
      ModelDesignerHostingOptions options = new ModelDesignerHostingOptions();
      configure?.Invoke(options);
      string basePath = "/" + options.BasePath.Trim('/');
      string frontend = string.IsNullOrWhiteSpace(options.FrontendFolder) ? null : Path.GetFullPath(options.FrontendFolder);

      app.Use(async (HttpContext context, RequestDelegate next) => {
        string path = context.Request.Path.Value ?? string.Empty;
        if (!path.Equals(basePath, StringComparison.OrdinalIgnoreCase) &&
            !path.StartsWith(basePath + "/", StringComparison.OrdinalIgnoreCase)) {
          await next(context);
          return;
        }
        if (options.OnlyLocal && !IsLocal(context)) {
          await SendJson(context, 403, new JsonObject { ["error"] = "Only for this machine." });
          return;
        }
        if (path.Equals(basePath, StringComparison.OrdinalIgnoreCase)) {
          context.Response.Redirect(basePath + "/" + context.Request.QueryString);
          return;
        }
        string rest = path.Substring(basePath.Length + 1);
        if (rest.StartsWith("api/", StringComparison.OrdinalIgnoreCase)) {
          ModelDesignerService service = context.RequestServices.GetRequiredService<ModelDesignerService>();
          await HandleApi(context, service, rest.Substring(4));
          return;
        }
        await ServeFrontend(context, frontend, rest);
      });
      return app;
    }

    private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions {
      PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
      Converters = { new JsonStringEnumConverter() }
    };

    private sealed class ApiException : Exception {
      public int Status { get; }
      public ApiException(int status, string message) : base(message) {
        this.Status = status;
      }
    }

    internal static string VersionOf(byte[] content) {
      return Convert.ToHexString(SHA1.HashData(content)).Substring(0, 16).ToLowerInvariant();
    }

    private static async Task HandleApi(HttpContext context, ModelDesignerService service, string operation) {
      string method = context.Request.Method;
      try {
        if (!HttpMethods.IsGet(method) && !context.Request.Headers.ContainsKey("X-ModelDesigner")) {
          throw new ApiException(403, "Changes need the header X-ModelDesigner.");
        }
        switch (operation.ToLowerInvariant()) {
          case "model" when HttpMethods.IsGet(method):
            await SendJson(context, 200, ModelAnswer(service));
            return;
          case "model" when HttpMethods.IsPut(method): {
              JsonObject body = await ReadBody(context);
              string content = body["content"]?.GetValueKind() == JsonValueKind.String ? body["content"].GetValue<string>() : null;
              string version = body["version"]?.GetValueKind() == JsonValueKind.String ? body["version"].GetValue<string>() : null;
              if (content == null) {
                throw new ApiException(400, "No content.");
              }
              string file = service.GetSchemaJsonFilePath();
              if (version != null && File.Exists(file) && VersionOf(File.ReadAllBytes(file)) != version) {
                throw new ApiException(409, $"'{Path.GetFileName(file)}' was changed meanwhile.");
              }
              try {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                service.SaveSchema(content);
              }
              catch (JsonException ex) {
                throw new ApiException(400, "The model is no valid schema: " + ex.Message);
              }
              await SendJson(context, 200, new JsonObject { ["version"] = VersionOf(File.ReadAllBytes(file)) });
              return;
            }
          case "generate-code" when HttpMethods.IsPost(method): {
              if (!File.Exists(service.GetSchemaJsonFilePath())) {
                throw new ApiException(409, "Save the model first.");
              }
              string[] files = service.GenerateCodeFromJson();
              await SendJson(context, 200, new JsonObject {
                ["files"] = new JsonArray(files.Select((f) => (JsonNode)JsonValue.Create(f)).ToArray())
              });
              return;
            }
          case "model-from-code" when HttpMethods.IsPost(method):
            service.GenerateJsonFromCode();
            await SendJson(context, 200, ModelAnswer(service));
            return;
          default:
            throw new ApiException(404, "Unknown interface.");
        }
      }
      catch (ApiException ex) {
        await SendJson(context, ex.Status, new JsonObject { ["error"] = ex.Message });
      }
      catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException) {
        await SendJson(context, 500, new JsonObject { ["error"] = ex.Message });
      }
      catch (Exception ex) when (ex.GetType() == typeof(Exception)) {
        // the generation reports its problems as plain exceptions (missing files, ...)
        await SendJson(context, 409, new JsonObject { ["error"] = ex.Message });
      }
    }

    private static JsonObject ModelAnswer(ModelDesignerService service) {
      string file = service.GetSchemaJsonFilePath();
      bool exists = File.Exists(file);
      byte[] bytes = exists ? File.ReadAllBytes(file) : null;
      ModelDesignerSettings s = service.Settings;
      return new JsonObject {
        ["schemaName"] = s.SchemaName,
        ["file"] = file,
        ["exists"] = exists,
        ["content"] = exists ? new UTF8Encoding(false).GetString(bytes).TrimStart('\uFEFF') : null,
        ["version"] = exists ? VersionOf(bytes) : null,
        ["dataStoreKind"] = s.DataStoreKind.ToString(),
        ["settings"] = JsonSerializer.SerializeToNode(new {
          entities = s.FullPath(s.EntitiesDirectory),
          domainObjects = s.FullPath(s.DomainObjectsDirectory),
          dataStoreInterface = s.FullPath(s.InterfaceDataStoreDirectory),
          dataStore = s.FullPath(s.EfDatastoreDirectory),
          dbContext = s.DataStoreKind == DataStoreKind.Ef ? s.FullPath(s.DbContextDirectory) : null,
          entitiesNamespace = s.EntitiesNamespace
        }, _JsonOptions)
      };
    }

    private static bool IsLocal(HttpContext context) {
      IPAddress remote = context.Connection.RemoteIpAddress;
      string host = context.Request.Host.Host ?? string.Empty;
      bool localHost = host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host == "127.0.0.1" || host == "[::1]" || host == "::1";
      return localHost && (remote == null || IPAddress.IsLoopback(remote));
    }

    private static readonly Dictionary<string, string> _StaticTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
      [".html"] = "text/html; charset=utf-8",
      [".js"] = "text/javascript; charset=utf-8",
      [".css"] = "text/css; charset=utf-8",
      [".json"] = "application/json; charset=utf-8",
      [".map"] = "application/json; charset=utf-8",
      [".txt"] = "text/plain; charset=utf-8",
      [".svg"] = "image/svg+xml",
      [".png"] = "image/png",
      [".ico"] = "image/x-icon",
      [".woff"] = "font/woff",
      [".woff2"] = "font/woff2",
      [".ttf"] = "font/ttf"
    };

    private static async Task ServeFrontend(HttpContext context, string frontend, string rest) {
      if (frontend == null || !File.Exists(Path.Combine(frontend, "index.html"))) {
        context.Response.StatusCode = 404;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync("The model designer is not built: build js/schema-editor and name its 'build' folder as FrontendFolder.");
        return;
      }
      string file = null;
      if (rest.Length > 0 && !rest.Split('/').Any((s) => s == ".." || s.Length == 0)) {
        string candidate = Path.GetFullPath(Path.Combine(frontend, rest.Replace('/', Path.DirectorySeparatorChar)));
        if (candidate.StartsWith(frontend.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(candidate)) {
          file = candidate;
        }
      }
      file ??= Path.Combine(frontend, "index.html");
      context.Response.ContentType = _StaticTypes.TryGetValue(Path.GetExtension(file), out string type) ? type : "application/octet-stream";
      context.Response.Headers.CacheControl = file.EndsWith("index.html", StringComparison.OrdinalIgnoreCase) ? "no-cache" : "public, max-age=300";
      context.Response.Headers.XContentTypeOptions = "nosniff";
      await context.Response.SendFileAsync(file);
    }

    private const int MaxBody = 10 * 1024 * 1024;

    private static async Task<JsonObject> ReadBody(HttpContext context) {
      if (context.Request.ContentLength > MaxBody) {
        throw new ApiException(413, "The model is too large.");
      }
      using MemoryStream buffer = new MemoryStream();
      byte[] chunk = new byte[81920];
      int read;
      while ((read = await context.Request.Body.ReadAsync(chunk)) > 0) {
        if (buffer.Length + read > MaxBody) {
          throw new ApiException(413, "The model is too large.");
        }
        buffer.Write(chunk, 0, read);
      }
      try {
        return (buffer.Length == 0 ? null : JsonNode.Parse(buffer.ToArray()) as JsonObject) ?? throw new ApiException(400, "The request is not JSON.");
      }
      catch (JsonException) {
        throw new ApiException(400, "The request is not JSON.");
      }
    }

    private static async Task SendJson(HttpContext context, int status, JsonNode body) {
      byte[] bytes = Encoding.UTF8.GetBytes(body.ToJsonString());
      context.Response.StatusCode = status;
      context.Response.ContentType = "application/json; charset=utf-8";
      context.Response.Headers.CacheControl = "no-store";
      context.Response.ContentLength = bytes.Length;
      await context.Response.Body.WriteAsync(bytes);
    }

  }

}
