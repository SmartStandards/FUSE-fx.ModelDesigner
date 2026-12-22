using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FUSE_fx.ModelDesigner {

  /// <summary> how the generated data store keeps its records </summary>
  public enum DataStoreKind {
    /// <summary> Entity Framework: DbContext + EfDataStore (SQL Server) </summary>
    Ef = 0,
    /// <summary> InMemoryDataStore of FUSE-fx.RepositoryContract: no database, records live in the process </summary>
    InMemory = 1
  }

  /// <summary>
  /// Where the model is and where its code goes, with names and options of the generation
  /// (also the content of 'GenerationSettings.json'). Relative directories are relative to BaseDirectory.
  /// An empty output directory means the directory of the schema JSON.
  /// </summary>
  public class ModelDesignerSettings {

    /// <summary> directory that relative paths start from; default: the current directory </summary>
    public string BaseDirectory { get; set; } = string.Empty;

    public string SchemaJsonDirectory { get; set; } = string.Empty;
    public string EntitiesDirectory { get; set; } = string.Empty;
    public string DbContextDirectory { get; set; } = string.Empty;
    public string DomainObjectsDirectory { get; set; } = string.Empty;
    /// <summary> also the directory of the in-memory data store </summary>
    public string EfDatastoreDirectory { get; set; } = string.Empty;
    public string InterfaceDataStoreDirectory { get; set; } = string.Empty;

    public string SchemaName { get; set; } = "MySchema";
    public string EntitiesNamespace { get; set; } = "MySchema.PersistenceE";
    public string DbContextNamespace { get; set; } = "MySchema.PersistenceD";
    public string DbContextName { get; set; } = "MySchemaDbContext";
    /// <summary> also the namespace of the in-memory data store </summary>
    public string EfDatastoreNamespace { get; set; } = "MySchema.PersistenceEfD";
    public string DomainObjectsNamespace { get; set; } = "MySchema.PersistenceDo";
    public string InterfaceDataStoreNamespace { get; set; } = "MySchema.PersistenceI";

    public bool GenerateDomainObjectSelectors { get; set; }
    public bool GenerateDomainObjectCopyMethods { get; set; }

    public DataStoreKind DataStoreKind { get; set; } = DataStoreKind.Ef;

    /// <summary> the absolute path of a configured directory </summary>
    public string FullPath(string directory) {
      if (string.IsNullOrWhiteSpace(directory)) {
        return directory;
      }
      string baseDirectory = string.IsNullOrWhiteSpace(this.BaseDirectory) ? Directory.GetCurrentDirectory() : this.BaseDirectory;
      return Path.GetFullPath(Path.Combine(baseDirectory, directory));
    }

    /// <summary>
    /// Reads settings like 'GenerationSettings.json' (names case insensitive, missing values keep the defaults).
    /// Returns the defaults when the file does not exist or is no valid JSON.
    /// </summary>
    public static ModelDesignerSettings FromFile(string path) {
      ModelDesignerSettings result = new ModelDesignerSettings { BaseDirectory = Path.GetDirectoryName(Path.GetFullPath(path)) ?? string.Empty };
      if (!File.Exists(path)) {
        return result;
      }
      try {
        ModelDesignerSettings read = JsonSerializer.Deserialize<ModelDesignerSettings>(
          File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } }
        );
        if (read == null) {
          return result;
        }
        foreach (var property in typeof(ModelDesignerSettings).GetProperties()) {
          object value = property.GetValue(read);
          if (value is string text && string.IsNullOrWhiteSpace(text)) {
            continue;
          }
          if (property.Name == nameof(BaseDirectory)) {
            continue;
          }
          property.SetValue(result, value);
        }
        return result;
      }
      catch (JsonException) {
        return result;
      }
    }

  }

}
