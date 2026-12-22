using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FUSE_fx.ModelDesigner.Tests {

  [TestClass]
  public class ModelDesignerTests {

    private const string Model = """
      { "entities": [
          { "name": "Article", "primaryKeyIndexName": "PK", "indices": [ { "name": "PK", "unique": true, "memberFieldNames": ["Id"] } ],
            "fields": [ { "name": "Id", "type": "Int32", "required": true }, { "name": "Name", "type": "String", "required": true } ] } ],
        "relations": [], "knownValueRanges": [] }
      """;

    private string _Folder;

    [TestInitialize]
    public void Init() {
      _Folder = Path.Combine(Path.GetTempPath(), "modeldesigner-tests-" + Guid.NewGuid().ToString("N"));
      Directory.CreateDirectory(_Folder);
    }

    [TestCleanup]
    public void Cleanup() {
      if (Directory.Exists(_Folder)) Directory.Delete(_Folder, true);
    }

    [TestMethod]
    public void SettingsFromFile_ReadsNamesCaseInsensitiveAndTheKindAsText() {
      string file = Path.Combine(_Folder, "GenerationSettings.json");
      File.WriteAllText(file, """{ "schemaName": "Inventory", "SCHEMAJSONDIRECTORY": "Model", "dataStoreKind": "InMemory", "entitiesNamespace": "" }""");
      ModelDesignerSettings s = ModelDesignerSettings.FromFile(file);
      Assert.AreEqual("Inventory", s.SchemaName);
      Assert.AreEqual(DataStoreKind.InMemory, s.DataStoreKind);
      Assert.AreEqual("MySchema.PersistenceE", s.EntitiesNamespace, "empty values keep the defaults");
      Assert.AreEqual(Path.Combine(_Folder, "Model"), s.FullPath(s.SchemaJsonDirectory), "relative to the file");
      Assert.AreEqual(DataStoreKind.Ef, ModelDesignerSettings.FromFile(Path.Combine(_Folder, "missing.json")).DataStoreKind);
    }

    [TestMethod]
    public void InMemory_WritesNoDbContextButAnInMemoryDataStore() {
      File.WriteAllText(Path.Combine(_Folder, "Inventory.json"), Model);
      ModelDesignerSettings s = new ModelDesignerSettings {
        BaseDirectory = _Folder, SchemaJsonDirectory = ".", EfDatastoreDirectory = "Store", SchemaName = "Inventory",
        EfDatastoreNamespace = "Inventory.Store", DataStoreKind = DataStoreKind.InMemory
      };
      string[] files = new ModelDesignerService(s).GenerateCodeFromJson().Select((f) => Path.GetRelativePath(_Folder, f)).ToArray();
      CollectionAssert.AreEquivalent(new[] { "GeneratedEntities.cs", "IInventoryDataStore.cs", Path.Combine("Store", "InventoryInMemoryDataStore.cs") }, files);
      string store = File.ReadAllText(Path.Combine(_Folder, "Store", "InventoryInMemoryDataStore.cs"));
      StringAssert.Contains(store, "public class InventoryInMemoryDataStore");
      StringAssert.Contains(store, ": InMemoryDataStore, IInventoryDataStore");
      StringAssert.Contains(store, "public IRepository<Article, Int32> Articles => GetRepository<Article, Int32>();");
      Assert.IsFalse(File.Exists(Path.Combine(_Folder, "MySchemaDbContext.cs")));
    }

    [TestMethod]
    public void Ef_StaysAsBefore() {
      File.WriteAllText(Path.Combine(_Folder, "Inventory.json"), Model);
      ModelDesignerSettings s = new ModelDesignerSettings { BaseDirectory = _Folder, SchemaJsonDirectory = ".", SchemaName = "Inventory", DbContextName = "InventoryDbContext" };
      string[] names = new ModelDesignerService(s).GenerateCodeFromJson().Select(Path.GetFileName).ToArray();
      CollectionAssert.AreEquivalent(new[] { "GeneratedEntities.cs", "InventoryDbContext.cs", "IInventoryDataStore.cs", "InventoryEfDataStore.cs" }, names);
    }

    private async Task<(IHost host, HttpClient client)> StartHost(string frontend = null) {
      IHost host = await new HostBuilder()
        .ConfigureWebHost((web) => web
          .UseTestServer()
          .ConfigureServices((services) => services.AddModelDesigner((s) => {
            s.BaseDirectory = _Folder;
            s.SchemaJsonDirectory = "Model";
            s.SchemaName = "Inventory";
            s.DataStoreKind = DataStoreKind.InMemory;
          }))
          .Configure((app) => {
            app.UseModelDesigner((o) => { o.BasePath = "/modeldesigner"; o.FrontendFolder = frontend; });
            app.Run((c) => { c.Response.StatusCode = 418; return Task.CompletedTask; });
          }))
        .StartAsync();
      HttpClient client = host.GetTestClient();
      client.BaseAddress = new Uri("http://localhost/");
      return (host, client);
    }

    private static HttpRequestMessage Change(HttpMethod method, string url, object body = null) {
      HttpRequestMessage request = new HttpRequestMessage(method, url);
      request.Headers.Add("X-ModelDesigner", "1");
      if (body != null) request.Content = JsonContent.Create(body);
      return request;
    }

    [TestMethod]
    public async Task Api_SavesTheModelWithVersionsAndGeneratesItsCode() {
      var (host, client) = await StartHost();
      using (host) {
        JsonObject empty = await client.GetFromJsonAsync<JsonObject>("modeldesigner/api/model");
        Assert.AreEqual(false, empty["exists"].GetValue<bool>());
        Assert.AreEqual("InMemory", empty["dataStoreKind"].GetValue<string>());

        var withoutHeader = await client.PutAsJsonAsync("modeldesigner/api/model", new { content = Model });
        Assert.AreEqual(HttpStatusCode.Forbidden, withoutHeader.StatusCode);

        var generateFirst = await client.SendAsync(Change(HttpMethod.Post, "modeldesigner/api/generate-code"));
        Assert.AreEqual(HttpStatusCode.Conflict, generateFirst.StatusCode, "nothing saved yet");

        var saved = await client.SendAsync(Change(HttpMethod.Put, "modeldesigner/api/model", new { content = Model }));
        Assert.AreEqual(HttpStatusCode.OK, saved.StatusCode);
        string version = (await saved.Content.ReadFromJsonAsync<JsonObject>())["version"].GetValue<string>();
        Assert.IsTrue(File.Exists(Path.Combine(_Folder, "Model", "Inventory.json")));

        JsonObject loaded = await client.GetFromJsonAsync<JsonObject>("modeldesigner/api/model");
        Assert.AreEqual(version, loaded["version"].GetValue<string>());
        Assert.AreEqual(Model, loaded["content"].GetValue<string>());

        var second = await client.SendAsync(Change(HttpMethod.Put, "modeldesigner/api/model", new { content = Model.Replace("Article", "Item"), version }));
        Assert.AreEqual(HttpStatusCode.OK, second.StatusCode);
        var stale = await client.SendAsync(Change(HttpMethod.Put, "modeldesigner/api/model", new { content = Model, version }));
        Assert.AreEqual(HttpStatusCode.Conflict, stale.StatusCode);

        var invalid = await client.SendAsync(Change(HttpMethod.Put, "modeldesigner/api/model", new { content = "{ no json" }));
        Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);

        var generated = await client.SendAsync(Change(HttpMethod.Post, "modeldesigner/api/generate-code"));
        Assert.AreEqual(HttpStatusCode.OK, generated.StatusCode);
        string[] files = (await generated.Content.ReadFromJsonAsync<JsonObject>())["files"].AsArray().Select((f) => Path.GetFileName(f.GetValue<string>())).ToArray();
        CollectionAssert.Contains(files, "InventoryInMemoryDataStore.cs");
        StringAssert.Contains(File.ReadAllText(Path.Combine(_Folder, "Model", "GeneratedEntities.cs")), "public class Item");
      }
    }

    [TestMethod]
    public async Task Hosting_ServesTheFrontendOnlyBelowItsPathAndOnlyLocally() {
      string frontend = Path.Combine(_Folder, "build");
      Directory.CreateDirectory(Path.Combine(frontend, "static"));
      File.WriteAllText(Path.Combine(frontend, "index.html"), "<html>designer</html>");
      File.WriteAllText(Path.Combine(frontend, "static", "main.js"), "console.log(1)");
      var (host, client) = await StartHost(frontend);
      using (host) {
        var redirect = await client.GetAsync("modeldesigner");
        Assert.AreEqual(HttpStatusCode.Redirect, redirect.StatusCode);
        Assert.AreEqual("<html>designer</html>", await client.GetStringAsync("modeldesigner/"));
        Assert.AreEqual("console.log(1)", await client.GetStringAsync("modeldesigner/static/main.js"));
        File.WriteAllText(Path.Combine(_Folder, "secret.json"), "secret");
        Assert.AreEqual("<html>designer</html>", await client.GetStringAsync("modeldesigner/..%2Fsecret.json"), "no way out of the folder");
        Assert.AreEqual("<html>designer</html>", await client.GetStringAsync("modeldesigner/static/..%5C..%5Csecret.json"));
        Assert.AreEqual((HttpStatusCode)418, (await client.GetAsync("other")).StatusCode, "other paths go on");

        HttpRequestMessage foreign = new HttpRequestMessage(HttpMethod.Get, "http://evil.example/modeldesigner/api/model");
        Assert.AreEqual(HttpStatusCode.Forbidden, (await client.SendAsync(foreign)).StatusCode);
      }
    }

  }
}
