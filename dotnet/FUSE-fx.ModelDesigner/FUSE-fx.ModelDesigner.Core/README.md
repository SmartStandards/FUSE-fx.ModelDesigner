# FUSE-fx.ModelDesigner.Core

The model logic of the FUSE-fx model designer, without WinForms: it reads and writes the model (schema JSON of
`FUSE-fx.ModelDescription`) and generates its code. The WinForms app (`FUSE-fx.ModelDesigner.App`) uses it, and any
ASP.NET Core application can host the designer with it.

## Settings

`ModelDesignerSettings` (also the content of `GenerationSettings.json`, read with `ModelDesignerSettings.FromFile`):
directories of the model and of each kind of generated file (relative to `BaseDirectory`; empty = directory of the
model), names and namespaces, `GenerateDomainObjectSelectors`, `GenerateDomainObjectCopyMethods` and
`DataStoreKind`:

| `DataStoreKind` | Generated data store |
|---|---|
| `Ef` (default) | `{DbContextName}.cs` (SQL Server) and `{SchemaName}EfDataStore` |
| `InMemory` | `{SchemaName}InMemoryDataStore` on `InMemoryDataStore` of FUSE-fx.RepositoryContract: no database, the records live in the process; created with the `SchemaRoot` of the model |

Both implement `I{SchemaName}DataStore` (one `IRepository<TEntity, TKey>` per entity). The in-memory store needs
`FUSE-fx.RepositoryContract` and, at runtime, `FUSE-fx.EntityAnnotations`.

## Hosting

```csharp
builder.Services.AddModelDesigner((s) => {
  s.BaseDirectory = "<project of the model>";
  s.SchemaJsonDirectory = "Model";
  s.EntitiesDirectory = "Generated";
  s.SchemaName = "Inventory";
  s.DataStoreKind = DataStoreKind.InMemory;
});
...
app.UseModelDesigner((o) => {
  o.BasePath = "/modeldesigner";
  o.FrontendFolder = "<build of js/schema-editor>";
});
```

`UseModelDesigner` must come before middleware that answers every path (an SPA fallback). Below the base path:

| Request | Answer |
|---|---|
| `GET api/model` | `{ schemaName, file, exists, content, version, dataStoreKind, settings }` |
| `PUT api/model` `{ content, version? }` | `{ version }`; 409 when the file changed since `version` was read, 400 for no valid model |
| `POST api/generate-code` | `{ files }`: the code of the saved model |
| `POST api/model-from-code` | the model read from `GeneratedEntities.cs` (like `GET api/model`) |
| other paths | the frontend (`index.html` for unknown ones) |

Only requests of this machine are answered (`OnlyLocal`, default on): the designer writes files of the host. Changes
need the header `X-ModelDesigner`, which a foreign page cannot send without a CORS preflight.

The frontend (`js/schema-editor`) uses this interface when it does not run in WebView2; its build has relative paths
and runs below any base path.
