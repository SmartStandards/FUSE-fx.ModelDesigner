using System;
using System.Data.ModelDescription;
using System.IO;
using FUSE_fx.ModelDesigner;

namespace SchemaEditor {

  /// <summary>
  /// The model logic of the WinForms app. It lives in FUSE-fx.ModelDesigner.Core (ModelDesignerService);
  /// this class keeps the static access of the app and reads 'GenerationSettings.json' next to the program.
  /// </summary>
  internal class SchemaEditorService {

    private static readonly ModelDesignerSettings _Settings = LoadGenerationSettings();
    private static readonly ModelDesignerService _Service = new ModelDesignerService(_Settings);

    private static ModelDesignerSettings LoadGenerationSettings() {
      ModelDesignerSettings settings = ModelDesignerSettings.FromFile(Path.Combine(AppContext.BaseDirectory, "GenerationSettings.json"));
      if (string.IsNullOrWhiteSpace(settings.SchemaJsonDirectory)) {
        settings.SchemaJsonDirectory = "F:\\dev\\test";
      }
      return settings;
    }

    public static string SchemaJsonDirectory { get => _Settings.SchemaJsonDirectory; internal set => _Settings.SchemaJsonDirectory = value; }
    public static string EntitiesDirectory { get => _Settings.EntitiesDirectory; internal set => _Settings.EntitiesDirectory = value; }
    public static string DbContextDirectory { get => _Settings.DbContextDirectory; internal set => _Settings.DbContextDirectory = value; }
    public static string DomainObjectsDirectory { get => _Settings.DomainObjectsDirectory; internal set => _Settings.DomainObjectsDirectory = value; }
    public static string EfDatastoreDirectory { get => _Settings.EfDatastoreDirectory; internal set => _Settings.EfDatastoreDirectory = value; }
    public static string InterfaceDataStoreDirectory { get => _Settings.InterfaceDataStoreDirectory; internal set => _Settings.InterfaceDataStoreDirectory = value; }
    public static string SchemaName { get => _Settings.SchemaName; internal set => _Settings.SchemaName = value; }
    public static string EntitiesNamespace { get => _Settings.EntitiesNamespace; internal set => _Settings.EntitiesNamespace = value; }
    public static string DbContextNamespace { get => _Settings.DbContextNamespace; internal set => _Settings.DbContextNamespace = value; }
    public static string DbContextName { get => _Settings.DbContextName; internal set => _Settings.DbContextName = value; }
    public static string EfDatastoreNamespace { get => _Settings.EfDatastoreNamespace; internal set => _Settings.EfDatastoreNamespace = value; }
    public static string DomainObjectsNamespace { get => _Settings.DomainObjectsNamespace; internal set => _Settings.DomainObjectsNamespace = value; }
    public static string InterfaceDataStoreNamespace { get => _Settings.InterfaceDataStoreNamespace; internal set => _Settings.InterfaceDataStoreNamespace = value; }
    public static string WebApiBaseUrl { get; internal set; } = "http://127.0.0.1:5008/";
    public static bool GenerateDomainObjectSelectors { get => _Settings.GenerateDomainObjectSelectors; internal set => _Settings.GenerateDomainObjectSelectors = value; }
    public static bool GenerateDomainObjectCopyMethods { get => _Settings.GenerateDomainObjectCopyMethods; internal set => _Settings.GenerateDomainObjectCopyMethods = value; }
    public static DataStoreKind DataStoreKind { get => _Settings.DataStoreKind; internal set => _Settings.DataStoreKind = value; }

    internal static string GetSchemaJsonFilePath() => _Service.GetSchemaJsonFilePath();

    public static void SaveSchema(string schemaData) => _Service.SaveSchema(schemaData);

    internal static string LoadSchemaJson() => _Service.LoadSchemaJson();

    internal static SchemaRoot LoadSchema(bool mustExist = true) => _Service.LoadSchema(mustExist);

    internal static void GenerateJsonFromCode() => _Service.GenerateJsonFromCode();

    internal static void GenerateCodeFromJson() => _Service.GenerateCodeFromJson();

    internal static void GenerateDbContextFromJson() => _Service.GenerateDbContextFromJson();
  }
}
