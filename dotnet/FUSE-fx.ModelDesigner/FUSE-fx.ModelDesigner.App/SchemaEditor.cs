using System;
using System.Collections.Generic;
using System.Data.ModelDescription;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SchemaEditor {
  internal class SchemaEditorService {
    public static string SchemaJsonDirectory { get; internal set; } = "F:\\dev\\test";
    public static string EntitiesDirectory { get; internal set; } = string.Empty;
    public static string DbContextDirectory { get; internal set; } = string.Empty;
    public static string DomainObjectsDirectory { get; internal set; } = string.Empty;
    public static string EfDatastoreDirectory { get; internal set; } = string.Empty;
    public static string InterfaceDataStoreDirectory { get; internal set; } = string.Empty;
    public static string SchemaName { get; internal set; } = "MySchema";
    public static string EntitiesNamespace { get; internal set; } = "MySchema.PersistenceE";
    public static string DbContextNamespace { get; internal set; } = "MySchema.PersistenceD";
    public static string DbContextName { get; internal set; } = "MySchemaDbContext";
    public static string EfDatastoreNamespace { get; internal set; } = "MySchema.PersistenceEfD";
    public static string DomainObjectsNamespace { get; internal set; } = "MySchema.PersistenceDo";
    public static string InterfaceDataStoreNamespace { get; internal set; } = "MySchema.PersistenceI";
    public static string WebApiBaseUrl { get; internal set; } = "http://127.0.0.1:5008/";
    public static bool GenerateDomainObjectSelectors { get; internal set; }
    public static bool GenerateDomainObjectCopyMethods { get; internal set; }

    static SchemaEditorService() {
      LoadGenerationSettings();
    }

    private static void LoadGenerationSettings() {
      string settingsFilePath = Path.Combine(AppContext.BaseDirectory, "GenerationSettings.json");
      if (!File.Exists(settingsFilePath)) {
        return;
      }

      var options = new JsonSerializerOptions {
        PropertyNameCaseInsensitive = true
      };

      try {
        GenerationSettings? generationSettings = JsonSerializer.Deserialize<GenerationSettings>(
          File.ReadAllText(settingsFilePath), options
        );

        if (!string.IsNullOrWhiteSpace(generationSettings?.SchemaJsonDirectory)) {
          SchemaJsonDirectory = generationSettings.SchemaJsonDirectory;
        }
        if (!string.IsNullOrWhiteSpace(generationSettings?.EntitiesDirectory)) {
          EntitiesDirectory = generationSettings.EntitiesDirectory;
        }
        if (!string.IsNullOrWhiteSpace(generationSettings?.DbContextDirectory)) {
          DbContextDirectory = generationSettings.DbContextDirectory;
        }
        if (!string.IsNullOrWhiteSpace(generationSettings?.DomainObjectsDirectory)) {
          DomainObjectsDirectory = generationSettings.DomainObjectsDirectory;
        }
        if (!string.IsNullOrWhiteSpace(generationSettings?.EfDatastoreDirectory)) {
          EfDatastoreDirectory = generationSettings.EfDatastoreDirectory;
        }
        if (!string.IsNullOrWhiteSpace(generationSettings?.InterfaceDataStoreDirectory)) {
          InterfaceDataStoreDirectory = generationSettings.InterfaceDataStoreDirectory;
        }
        if (!string.IsNullOrWhiteSpace(generationSettings?.SchemaName)) {
          SchemaName = generationSettings.SchemaName;
        }
        if (!string.IsNullOrWhiteSpace(generationSettings?.EntitiesNamespace)) {
          EntitiesNamespace = generationSettings.EntitiesNamespace;
        }
        if (!string.IsNullOrWhiteSpace(generationSettings?.DbContextNamespace)) {
          DbContextNamespace = generationSettings.DbContextNamespace;
        }
        if (!string.IsNullOrWhiteSpace(generationSettings?.DbContextName)) {
          DbContextName = generationSettings.DbContextName;
        }
        if (!string.IsNullOrWhiteSpace(generationSettings?.EfDatastoreNamespace)) {
          EfDatastoreNamespace = generationSettings.EfDatastoreNamespace;
        }
        if (!string.IsNullOrWhiteSpace(generationSettings?.DomainObjectsNamespace)) {
          DomainObjectsNamespace = generationSettings.DomainObjectsNamespace;
        }
        if (!string.IsNullOrWhiteSpace(generationSettings?.InterfaceDataStoreNamespace)) {
          InterfaceDataStoreNamespace = generationSettings.InterfaceDataStoreNamespace;
        }
        GenerateDomainObjectSelectors = generationSettings?.GenerateDomainObjectSelectors ?? GenerateDomainObjectSelectors;
        GenerateDomainObjectCopyMethods = generationSettings?.GenerateDomainObjectCopyMethods ?? GenerateDomainObjectCopyMethods;
      } catch (JsonException) {
      }
    }

    private sealed class GenerationSettings {
      public string? SchemaJsonDirectory { get; set; }
      public string? EntitiesDirectory { get; set; }
      public string? DbContextDirectory { get; set; }
      public string? DomainObjectsDirectory { get; set; }
      public string? EfDatastoreDirectory { get; set; }
      public string? InterfaceDataStoreDirectory { get; set; }
      public string? SchemaName { get; set; }
      public string? EntitiesNamespace { get; set; }
      public string? DbContextNamespace { get; set; }
      public string? DbContextName { get; set; }
      public string? EfDatastoreNamespace { get; set; }
      public string? DomainObjectsNamespace { get; set; }
      public string? InterfaceDataStoreNamespace { get; set; }
      public bool? GenerateDomainObjectSelectors { get; set; }
      public bool? GenerateDomainObjectCopyMethods { get; set; }
    }

    internal static string GetSchemaJsonFilePath() {
      return Path.Combine(SchemaJsonDirectory, $"{SchemaName}.json");
    }

    private static string GetOutputDirectory(string? configuredDirectory) {
      return string.IsNullOrWhiteSpace(configuredDirectory)
        ? SchemaJsonDirectory
        : configuredDirectory;
    }

    private static string GetOutputPath(string? configuredDirectory, string fileName) {
      string outputDirectory = GetOutputDirectory(configuredDirectory);
      Directory.CreateDirectory(outputDirectory);
      return Path.Combine(outputDirectory, fileName);
    }

    public static void SaveSchema(string schemaData) {

      var options = new JsonSerializerOptions {
        PropertyNameCaseInsensitive = true
      };

      SchemaRoot? schemaRoot = JsonSerializer.Deserialize<SchemaRoot>(
        schemaData, options
      );
      if (schemaRoot == null) {
        throw new Exception("Failed to deserialize schema data.");
      }

      File.WriteAllText(GetSchemaJsonFilePath(), schemaData);

    }
    internal static string LoadSchemaJson() {
      string schemaJsonFilePath = GetSchemaJsonFilePath();
      if (string.IsNullOrEmpty(schemaJsonFilePath) || !File.Exists(schemaJsonFilePath)) {
        throw new Exception(
          "Schema JSON file path is not set or file does not exist."
        );
      }
      string jsonData = File.ReadAllText(schemaJsonFilePath);
      return jsonData;

    }

    internal static SchemaRoot LoadSchema(bool mustExist = true) {
      string schemaJsonFilePath = GetSchemaJsonFilePath();
      if (string.IsNullOrEmpty(schemaJsonFilePath) || !File.Exists(schemaJsonFilePath)) {
        if (mustExist) {
          throw new Exception(
            "Schema JSON file path is not set or file does not exist."
          );
        } else {
          return new SchemaRoot();
        }
      }
      string jsonData = File.ReadAllText(schemaJsonFilePath);
      var options = new JsonSerializerOptions {
        PropertyNameCaseInsensitive = true
      };
      SchemaRoot schemaRoot = JsonSerializer.Deserialize<SchemaRoot>(jsonData, options)
        ?? throw new Exception("Failed to deserialize schema JSON.");
      return schemaRoot;

    }

    internal static void GenerateJsonFromCode() {
      string entitiesFilePath = GetOutputPath(EntitiesDirectory, "GeneratedEntities.cs");
      if (!File.Exists(entitiesFilePath))
        throw new Exception($"GeneratedEntities.cs not found at {entitiesFilePath}");

      SchemaRoot schemaRoot = ParseEntitiesCode(File.ReadAllText(entitiesFilePath));
      var jsonOptions = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

      SchemaRoot oldSchemaRoot = LoadSchema(false);
      DesignerData designerData = new DesignerData();

      var jsonOptions2 = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
      DesignerData? oldDesignerData = null;
      if (!string.IsNullOrEmpty(oldSchemaRoot.DesignerData)) {
        try {
          oldDesignerData = JsonSerializer.Deserialize<DesignerData>(oldSchemaRoot.DesignerData, jsonOptions2);
        } catch (Exception) {
        }
      }
      if (oldDesignerData != null) {
        foreach (NodeData oldNode in oldDesignerData.Nodes) {
          EntitySchema? foundEntitySchemaNew = schemaRoot.Entities.FirstOrDefault(e => e.Name == oldNode.EntitySchema.Name);
          if (foundEntitySchemaNew == null) continue;
          oldNode.EntitySchema = foundEntitySchemaNew;
          designerData.Nodes = designerData.Nodes.Append(oldNode).ToArray();
        }
        foreach (EdgeData oldEdge in oldDesignerData.Edges) {
          RelationSchema? foundRelationSchemaNew = schemaRoot.Relations.FirstOrDefault(r => r.Name == oldEdge.Relation.Name);
          if (foundRelationSchemaNew == null) continue;
          oldEdge.Relation = foundRelationSchemaNew;
          designerData.Edges = designerData.Edges.Append(oldEdge).ToArray();
        }
      }
      schemaRoot.DesignerData = JsonSerializer.Serialize(designerData, jsonOptions);
      File.WriteAllText(GetSchemaJsonFilePath(), JsonSerializer.Serialize(schemaRoot, jsonOptions));
    }

    private static SchemaRoot ParseEntitiesCode(string code) {
      var entities = new List<EntitySchema>();
      var allRelations = new List<RelationSchema>();

      var lines = code.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');

      EntitySchema currentEntity = null;
      var pendingRelations = new List<RelationSchema>();
      var pendingIndices = new List<IndexSchema>();
      string pendingPkIndexName = null;
      string pendingEntitySummary = null;
      bool inEntitySummary = false;
      var entitySummaryLines = new List<string>();
      bool inFieldSummary = false;
      var fieldSummaryLines = new List<string>();
      var currentFields = new List<FieldSchema>();

      foreach (var rawLine in lines) {
        string line = rawLine.Trim();

        if (currentEntity == null) {
          // Entity-level doc summary
          if (line == "/// <summary>") { entitySummaryLines.Clear(); inEntitySummary = true; continue; }
          if (inEntitySummary) {
            if (line == "/// </summary>") { inEntitySummary = false; pendingEntitySummary = string.Join(" ", entitySummaryLines); } else entitySummaryLines.Add(line.TrimStart('/', ' ').Trim());
            continue;
          }

          // HasLookup
          var m = Regex.Match(line, @"^\[HasLookup\(""([^""]*)"",\s*""([^""]*)"",\s*""([^""]*)"",\s*(?:null|""[^""]*""),\s*""([^""]+)""\)\]$");
          if (m.Success) {
            pendingRelations.Add(new RelationSchema { Name = m.Groups[1].Value, ForeignKeyIndexName = m.Groups[2].Value, PrimaryNavigationName = m.Groups[3].Value, PrimaryEntityName = m.Groups[4].Value, IsLookupRelation = true });
            continue;
          }

          // HasPrincipal
          m = Regex.Match(line, @"^\[HasPrincipal\(""([^""]*)"",\s*""([^""]*)"",\s*""([^""]*)"",\s*(?:null|""[^""]*""),\s*""([^""]+)""\)\]$");
          if (m.Success) {
            pendingRelations.Add(new RelationSchema { Name = m.Groups[1].Value, ForeignKeyIndexName = m.Groups[2].Value, PrimaryNavigationName = m.Groups[3].Value, PrimaryEntityName = m.Groups[4].Value, IsLookupRelation = false });
            continue;
          }

          // PrimaryIdentity
          m = Regex.Match(line, @"^\[PrimaryIdentity\(""([^""]+)""\)\]$");
          if (m.Success) { pendingPkIndexName = m.Groups[1].Value; continue; }

          // UniquePropertyGroup / PropertyGroup
          m = Regex.Match(line, @"^\[(Unique)?PropertyGroup\(""([^""]+)""((?:,\s*""[^""]+"")*)\)\]$");
          if (m.Success) {
            bool unique = m.Groups[1].Value == "Unique";
            string[] fieldNames = Regex.Matches(m.Groups[3].Value, @"""([^""]+)""").Cast<Match>().Select(x => x.Groups[1].Value).ToArray();
            pendingIndices.Add(new IndexSchema { Name = m.Groups[2].Value, Unique = unique, MemberFieldNames = fieldNames });
            continue;
          }

          // Class declaration
          m = Regex.Match(line, @"^public class (\w+)(?:\s*:\s*(\w+))?\s*\{$");
          if (m.Success) {
            currentEntity = new EntitySchema {
              Name = m.Groups[1].Value,
              InheritedEntityName = m.Groups[2].Success ? m.Groups[2].Value : null,
              Summary = pendingEntitySummary ?? "",
              PrimaryKeyIndexName = pendingPkIndexName ?? "",
              Indices = pendingIndices.ToArray(),
            };
            foreach (var rel in pendingRelations) { rel.ForeignEntityName = currentEntity.Name; allRelations.Add(rel); }
            pendingRelations.Clear();
            pendingIndices.Clear();
            pendingPkIndexName = null;
            pendingEntitySummary = null;
            currentFields.Clear();
          }
        } else {
          // Field-level doc summary
          if (line == "/// <summary>") { fieldSummaryLines.Clear(); inFieldSummary = true; continue; }
          if (inFieldSummary) {
            if (line == "/// </summary>") inFieldSummary = false;
            else fieldSummaryLines.Add(line.TrimStart('/', ' ').Trim());
            continue;
          }

          // Property
          var m = Regex.Match(line, @"^public\s+(\S+)\s+(\w+)\s*\{\s*get;\s*set;\s*\}$");
          if (m.Success) {
            string rawType = m.Groups[1].Value;
            bool required = !rawType.EndsWith("?");
            string baseType = rawType.TrimEnd('?');
            if (baseType == "DateTime") baseType = "Date";
            currentFields.Add(new FieldSchema {
              Name = m.Groups[2].Value,
              Type = baseType,
              Required = required,
              Summary = fieldSummaryLines.Count > 0 ? string.Join(" ", fieldSummaryLines) : "",
            });
            fieldSummaryLines.Clear();
            continue;
          }

          // End of class
          if (line == "}") {
            currentEntity.Fields = currentFields.ToArray();
            entities.Add(currentEntity);
            currentEntity = null;
          }
        }
      }

      return new SchemaRoot {
        Entities = entities.ToArray(),
        Relations = allRelations.ToArray(),
        KnownValueRanges = Array.Empty<KnownValueRange>(),
      };
    }

    internal static void GenerateCodeFromJson() {
      SchemaRoot schemaRoot = LoadSchema();
      GenerateEntities(schemaRoot);
      GenerateDbContext(schemaRoot);
      GenerateFuseDatasore(schemaRoot);      
    }

    private static void GenerateFuseDatasore(SchemaRoot schemaRoot) {
      string contextName = SchemaName;

      string interfaceCode = GenerateFuseDatastoreInterfaceCode(schemaRoot, contextName);
      File.WriteAllText(GetOutputPath(InterfaceDataStoreDirectory, $"I{contextName}DataStore.cs"), interfaceCode);

      string implementationCode = GenerateFuseDatastoreImplementationCode(schemaRoot, contextName);
      File.WriteAllText(GetOutputPath(EfDatastoreDirectory, $"{contextName}EfDataStore.cs"), implementationCode);
    }

    private static string ResolvePkType(EntitySchema entity) {
      if (!string.IsNullOrEmpty(entity.PrimaryKeyIndexName)) {
        var pkIndex = entity.Indices.FirstOrDefault(i => i.Name == entity.PrimaryKeyIndexName);
        if (pkIndex != null && pkIndex.MemberFieldNames.Length == 1) {
          var pkField = entity.Fields.FirstOrDefault(f => f.Name == pkIndex.MemberFieldNames[0]);
          if (pkField != null) {
            return pkField.Type == "Date" ? "DateTime" : pkField.Type;
          }
        }
      }
      return "int";
    }

    private static string GetEntitiesNamespace() {
      return EntitiesNamespace;
    }

    private static string GetDbContextNamespace() {
      return DbContextNamespace;
    }

    private static string GetDbContextName() {
      return DbContextName;
    }

    private static string GetEfDatastoreNamespace() {
      return EfDatastoreNamespace;
    }

    private static string GetDomainObjectsNamespace() {
      return DomainObjectsNamespace;
    }

    private static string GetInterfaceDataStoreNamespace() {
      return InterfaceDataStoreNamespace;
    }

    private static string GetDomainObjectName(string entityName) {
      return entityName.EndsWith("Entity", StringComparison.Ordinal)
        ? entityName[..^"Entity".Length]
        : entityName;
    }

    private static string GetSetName(EntitySchema entity) {
      if (!string.IsNullOrEmpty(entity.NamePlural)) {
        return entity.NamePlural;
      }

      string entitySetBaseName = entity.Name.EndsWith("Entity", StringComparison.Ordinal)
        ? entity.Name[..^"Entity".Length]
        : entity.Name;

      return entitySetBaseName + "s";
    }

    private static bool HasDomainObject(string entityName) {
      return entityName.EndsWith("Entity", StringComparison.Ordinal);
    }

    private static bool HasDomainObject(EntitySchema entity) {
      return HasDomainObject(entity.Name);
    }

    private static string? GetInheritedDomainObjectName(string? inheritedEntityName) {
      if (string.IsNullOrEmpty(inheritedEntityName) || !HasDomainObject(inheritedEntityName)) {
        return null;
      }

      return GetDomainObjectName(inheritedEntityName);
    }

    private static IEnumerable<EntitySchema> GetEntityHierarchy(
      EntitySchema entity,
      IReadOnlyDictionary<string, EntitySchema> entityLookup
    ) {
      var hierarchy = new Stack<EntitySchema>();
      EntitySchema? currentEntity = entity;
      var visitedEntityNames = new HashSet<string>(StringComparer.Ordinal);

      while (currentEntity != null && visitedEntityNames.Add(currentEntity.Name)) {
        hierarchy.Push(currentEntity);

        if (string.IsNullOrEmpty(currentEntity.InheritedEntityName) ||
            !entityLookup.TryGetValue(currentEntity.InheritedEntityName, out currentEntity)) {
          currentEntity = null;
        }
      }

      return hierarchy;
    }

    private static IEnumerable<FieldSchema> GetAllFields(
      EntitySchema entity,
      IReadOnlyDictionary<string, EntitySchema> entityLookup
    ) {
      return GetEntityHierarchy(entity, entityLookup)
        .SelectMany(currentEntity => currentEntity.Fields);
    }

    private static bool HasInheritedDomainObject(
      EntitySchema entity,
      IReadOnlyDictionary<string, EntitySchema> entityLookup
    ) {
      return !string.IsNullOrEmpty(entity.InheritedEntityName)
        && entityLookup.TryGetValue(entity.InheritedEntityName, out var inheritedEntity)
        && HasDomainObject(inheritedEntity);
    }

    private static IEnumerable<FieldSchema> GetDomainObjectFields(
      EntitySchema entity,
      IReadOnlyDictionary<string, EntitySchema> entityLookup
    ) {
      return HasInheritedDomainObject(entity, entityLookup)
        ? entity.Fields
        : GetAllFields(entity, entityLookup);
    }

    private static string GenerateFuseDatastoreInterfaceCode(SchemaRoot schemaRoot, string contextName) {
      var sb = new StringBuilder();
      sb.AppendLine("// <auto-generated />");
      sb.AppendLine();
      sb.AppendLine("using System;");
      sb.AppendLine($"using {GetEntitiesNamespace()};");
      sb.AppendLine("using System.Data.Fuse;");
      sb.AppendLine();
      sb.AppendLine($"namespace {GetInterfaceDataStoreNamespace()} {{");
      sb.AppendLine($"  public interface I{contextName}DataStore {{");

      foreach (var entity in schemaRoot.Entities) {
        string pkType = ResolvePkType(entity);
        string setName = GetSetName(entity);
        sb.AppendLine($"    IRepository<{entity.Name}, {pkType}> {setName} {{ get; }}");
      }

      sb.AppendLine("  }");
      sb.AppendLine("}");
      return sb.ToString();
    }

    private static string GenerateFuseDatastoreImplementationCode(SchemaRoot schemaRoot, string contextName) {
      var sb = new StringBuilder();
      sb.AppendLine("// <auto-generated />");
      sb.AppendLine();
      sb.AppendLine("using System;");
      sb.AppendLine($"using {GetEntitiesNamespace()};");
      if (GetDbContextNamespace() != GetEntitiesNamespace()) {
        sb.AppendLine($"using {GetDbContextNamespace()};");
      }
      if (GetInterfaceDataStoreNamespace() != GetEntitiesNamespace() &&
          GetInterfaceDataStoreNamespace() != GetDbContextNamespace()) {
        sb.AppendLine($"using {GetInterfaceDataStoreNamespace()};");
      }
      sb.AppendLine("using System.Data.Fuse;");
      sb.AppendLine("using System.Data.Fuse.Ef;");
      sb.AppendLine("using System.Data.Fuse.Ef.InstanceManagement;");
      sb.AppendLine();
      sb.AppendLine($"namespace {GetEfDatastoreNamespace()} {{");
      sb.AppendLine($"  public class {contextName}EfDataStore");
      sb.AppendLine($"    : EfDataStore<{GetDbContextName()}>, I{contextName}DataStore {{");
      sb.AppendLine();
      sb.AppendLine($"    public {contextName}EfDataStore(");
      sb.AppendLine("      IDbContextInstanceProvider contextInstanceProvider");
      sb.AppendLine("    ) : base(contextInstanceProvider) {");
      sb.AppendLine("    }");
      sb.AppendLine();

      foreach (var entity in schemaRoot.Entities) {
        string pkType = ResolvePkType(entity);
        string setName = GetSetName(entity);
        sb.AppendLine($"    public IRepository<{entity.Name}, {pkType}> {setName} => GetRepository<{entity.Name}, {pkType}>();");
      }

      sb.AppendLine("  }");
      sb.AppendLine("}");
      return sb.ToString();
    }

    private static void GenerateDbContext(SchemaRoot schemaRoot) {
      string dbContextName = GetDbContextName();
      string dbContextCode = GenerateDbContextCsCode(schemaRoot, dbContextName);
      string outputPath = GetOutputPath(DbContextDirectory, $"{dbContextName}.cs");
      File.WriteAllText(outputPath, dbContextCode);
    }

    private static void GenerateEntities(SchemaRoot schemaRoot) {
      string entitiesCsCode = GenerateEntitesCsCode(schemaRoot);
      string entitiesOutputPath = GetOutputPath(EntitiesDirectory, "GeneratedEntities.cs");
      File.WriteAllText(entitiesOutputPath, entitiesCsCode);

      string domainObjectsOutputPath = GetOutputPath(DomainObjectsDirectory, "GeneratedDomainObjects.cs");
      string? domainObjectsCsCode = GenerateDomainObjectsCsCode(schemaRoot);
      if (domainObjectsCsCode == null) {
        if (File.Exists(domainObjectsOutputPath)) {
          File.Delete(domainObjectsOutputPath);
        }
      } else {
        File.WriteAllText(domainObjectsOutputPath, domainObjectsCsCode);
      }
    }

    internal static void GenerateDbContextFromJson() {
      SchemaRoot schemaRoot = LoadSchema();
      string dbContextName = GetDbContextName();
      string dbContextCode = GenerateDbContextCsCode(schemaRoot, dbContextName);
      string outputPath = GetOutputPath(DbContextDirectory, $"{dbContextName}.cs");
      File.WriteAllText(outputPath, dbContextCode);
    }

    private static string GenerateEntitesCsCode(SchemaRoot schemaRoot) {
      var sb = new StringBuilder();
      var entityLookup = schemaRoot.Entities.ToDictionary(entity => entity.Name, StringComparer.Ordinal);
      sb.AppendLine("// <auto-generated />");
      sb.AppendLine();
      sb.AppendLine("using System;");
      sb.AppendLine("using System.Data.ModelDescription;");
      sb.AppendLine("using System.ComponentModel.DataAnnotations;");
      if (GenerateDomainObjectSelectors) {
        sb.AppendLine("using System.Linq.Expressions;");
      }
      if ((GenerateDomainObjectSelectors || GenerateDomainObjectCopyMethods)
        && schemaRoot.Entities.Any(HasDomainObject)
        && GetDomainObjectsNamespace() != GetEntitiesNamespace()) {
        sb.AppendLine($"using {GetDomainObjectsNamespace()};");
      }
      sb.AppendLine();
      sb.AppendLine($"namespace {GetEntitiesNamespace()} {{");
      sb.AppendLine();

      var relationsByForeignEntity = schemaRoot.Relations
        .GroupBy(r => r.ForeignEntityName)
        .ToDictionary(g => g.Key, g => g.ToList());

      foreach (var entity in schemaRoot.Entities) {
        if (!string.IsNullOrEmpty(entity.Summary)) {
          sb.AppendLine("  /// <summary>");
          sb.AppendLine($"  /// {entity.Summary}");
          sb.AppendLine("  /// </summary>");
        }

        if (relationsByForeignEntity.TryGetValue(entity.Name, out var relations)) {
          foreach (var rel in relations) {
            if (!string.IsNullOrEmpty(rel.ForeignKeyIndexName)) {
              bool hasIndex = entity.Indices.Any(i => i.Name == rel.ForeignKeyIndexName);
              bool hasField = !hasIndex && entity.Fields.Any(f => f.Name == rel.ForeignKeyIndexName);
              if (hasField) {
                sb.AppendLine($"  [PropertyGroup(\"{rel.ForeignKeyIndexName}\", \"{rel.ForeignKeyIndexName}\")]");
              }
            }
            if (rel.IsLookupRelation) {
              sb.AppendLine($"  [HasLookup(\"{rel.Name}\", \"{rel.ForeignKeyIndexName}\", \"{rel.PrimaryNavigationName}\", null, \"{rel.PrimaryEntityName}\")]");
            } else {
              sb.AppendLine($"  [HasPrincipal(\"{rel.Name}\", \"{rel.ForeignKeyIndexName}\", \"{rel.PrimaryNavigationName}\", null, \"{rel.PrimaryEntityName}\")]");
            }
          }
        }

        if (!string.IsNullOrEmpty(entity.PrimaryKeyIndexName)) {
          sb.AppendLine($"  [PrimaryIdentity(\"{entity.PrimaryKeyIndexName}\")]");
        }

        foreach (var index in entity.Indices) {
          string attrName = index.Unique ? "UniquePropertyGroup" : "PropertyGroup";
          string fields = string.Join(", ", index.MemberFieldNames.Select(f => $"\"{f}\""));
          sb.AppendLine($"  [{attrName}(\"{index.Name}\", {fields})]");
        }

        string baseClass = string.IsNullOrEmpty(entity.InheritedEntityName)
          ? ""
          : $" : {entity.InheritedEntityName}";
        bool hasDomainObject = HasDomainObject(entity);
        string domainObjectName = GetDomainObjectName(entity.Name);

        sb.AppendLine($"  public class {entity.Name}{baseClass} {{");
        sb.AppendLine();

        foreach (var field in entity.Fields) {
          if (!string.IsNullOrEmpty(field.Summary)) {
            sb.AppendLine("    /// <summary>");
            sb.AppendLine($"    /// {field.Summary}");
            sb.AppendLine("    /// </summary>");
          }

          string resolvedType = field.Type == "Date" ? "DateTime" : field.Type;
          string typeName = field.Required ? resolvedType : $"{resolvedType}?";
          sb.AppendLine($"    public {typeName} {field.Name} {{ get; set; }}");
          sb.AppendLine();
        }

        if (hasDomainObject) {
          bool hasInheritedDomainObject = HasInheritedDomainObject(entity, entityLookup);
          string copyContentFromDeclaration = hasInheritedDomainObject
            ? $"public override void CopyContentFrom({domainObjectName} src)"
            : $"public virtual void CopyContentFrom({domainObjectName} src)";
          string copyContentToDeclaration = hasInheritedDomainObject
            ? $"public override void CopyContentTo({domainObjectName} target)"
            : $"public virtual void CopyContentTo({domainObjectName} target)";
          if (GenerateDomainObjectSelectors) {
            var allFields = GetAllFields(entity, entityLookup).ToArray();

            sb.AppendLine($"    public static Expression<Func<{domainObjectName}, {entity.Name}>> {entity.Name}Selector = (({domainObjectName} src) => new {entity.Name} {{");
            foreach (var field in allFields) {
              sb.AppendLine($"      {field.Name} = src.{field.Name},");
            }
            sb.AppendLine("    });");
            sb.AppendLine();

            sb.AppendLine($"    public static Expression<Func<{entity.Name}, {domainObjectName}>> {domainObjectName}Selector = (({entity.Name} src) => new {domainObjectName} {{");
            foreach (var field in allFields) {
              sb.AppendLine($"      {field.Name} = src.{field.Name},");
            }
            sb.AppendLine("    });");
            sb.AppendLine();
          }

          if (GenerateDomainObjectCopyMethods) {
            var copyFields = GetDomainObjectFields(entity, entityLookup).ToArray();

            sb.AppendLine($"    {copyContentFromDeclaration} {{");
            sb.AppendLine("      ArgumentNullException.ThrowIfNull(src);");
            if (hasInheritedDomainObject) {
              sb.AppendLine("      base.CopyContentFrom(src);");
            }
            foreach (var field in copyFields) {
              sb.AppendLine($"      {field.Name} = src.{field.Name};");
            }
            sb.AppendLine("    }");
            sb.AppendLine();

            sb.AppendLine($"    {copyContentToDeclaration} {{");
            sb.AppendLine("      ArgumentNullException.ThrowIfNull(target);");
            if (hasInheritedDomainObject) {
              sb.AppendLine("      base.CopyContentTo(target);");
            }
            foreach (var field in copyFields) {
              sb.AppendLine($"      target.{field.Name} = {field.Name};");
            }
            sb.AppendLine("    }");
            sb.AppendLine();
          }
        }

        sb.AppendLine("  }");
        sb.AppendLine();
      }

      sb.AppendLine("}");
      return sb.ToString();
    }

    private static string? GenerateDomainObjectsCsCode(SchemaRoot schemaRoot) {
      var sb = new StringBuilder();
      var entityLookup = schemaRoot.Entities.ToDictionary(entity => entity.Name, StringComparer.Ordinal);
      var domainObjectEntities = schemaRoot.Entities.Where(HasDomainObject).ToArray();

      if (domainObjectEntities.Length == 0) {
        return null;
      }

      sb.AppendLine("// <auto-generated />");
      sb.AppendLine();
      sb.AppendLine("using System;");
      sb.AppendLine();
      sb.AppendLine($"namespace {GetDomainObjectsNamespace()} {{");
      sb.AppendLine();

      foreach (var entity in domainObjectEntities) {
        if (!string.IsNullOrEmpty(entity.Summary)) {
          sb.AppendLine("  /// <summary>");
          sb.AppendLine($"  /// {entity.Summary}");
          sb.AppendLine("  /// </summary>");
        }

        string domainObjectName = GetDomainObjectName(entity.Name);
        string? inheritedDomainObjectName = GetInheritedDomainObjectName(entity.InheritedEntityName);
        string baseClass = string.IsNullOrEmpty(inheritedDomainObjectName)
          ? ""
          : $" : {inheritedDomainObjectName}";

        sb.AppendLine($"  public class {domainObjectName}{baseClass} {{");
        sb.AppendLine();

        foreach (var field in GetDomainObjectFields(entity, entityLookup)) {
          if (!string.IsNullOrEmpty(field.Summary)) {
            sb.AppendLine("    /// <summary>");
            sb.AppendLine($"    /// {field.Summary}");
            sb.AppendLine("    /// </summary>");
          }

          string resolvedType = field.Type == "Date" ? "DateTime" : field.Type;
          string typeName = field.Required ? resolvedType : $"{resolvedType}?";
          sb.AppendLine($"    public {typeName} {field.Name} {{ get; set; }}");
          sb.AppendLine();
        }

        sb.AppendLine("  }");
        sb.AppendLine();
      }

      sb.AppendLine("}");
      return sb.ToString();
    }

    private static string GenerateDbContextCsCode(SchemaRoot schemaRoot, string dbContextName) {
      var sb = new StringBuilder();
      var entityDict = schemaRoot.Entities.ToDictionary(e => e.Name);

      sb.AppendLine("// <auto-generated />");
      sb.AppendLine();
      sb.AppendLine("using System;");
      sb.AppendLine("using Microsoft.EntityFrameworkCore;");
      sb.AppendLine($"using {GetEntitiesNamespace()};");
      sb.AppendLine();
      sb.AppendLine($"namespace {GetDbContextNamespace()} {{");
      sb.AppendLine();
      sb.AppendLine($"  public class {dbContextName} : DbContext {{");
      sb.AppendLine();

      // Connection string field + property
      sb.AppendLine($"    private static string _ConnectionString = @\"Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog={SchemaName};Integrated Security=True;\";");
      sb.AppendLine();
      sb.AppendLine("    public static string ConnectionString { set => _ConnectionString = value; }");
      sb.AppendLine();

      // OnConfiguring
      sb.AppendLine("    protected override void OnConfiguring(DbContextOptionsBuilder options) {");
      sb.AppendLine("      options.UseLazyLoadingProxies();");
      sb.AppendLine("      options.UseSqlServer(_ConnectionString);");
      sb.AppendLine("    }");
      sb.AppendLine();

      // Migrate
      sb.AppendLine($"    public static void Migrate() {{");
      sb.AppendLine($"      using var ctx = new {dbContextName}();");
      sb.AppendLine("      ctx.Database.Migrate();");
      sb.AppendLine("    }");
      sb.AppendLine();

      // DbSet properties
      foreach (var entity in schemaRoot.Entities) {
        string setName = GetSetName(entity);
        sb.AppendLine($"    public DbSet<{entity.Name}> {setName} {{ get; set; }}");
      }

      sb.AppendLine();
      sb.AppendLine("    protected override void OnModelCreating(ModelBuilder modelBuilder) {");

      if (!string.IsNullOrWhiteSpace(SchemaName)) {
        sb.AppendLine($"      modelBuilder.HasDefaultSchema(\"{SchemaName}\");");
      }

      // Per-entity configuration
      foreach (var entity in schemaRoot.Entities) {
        sb.AppendLine();
        sb.AppendLine($"      modelBuilder.Entity<{entity.Name}>(entity => {{");

        var primaryKeyFieldNames = new HashSet<string>(StringComparer.Ordinal);

        // Primary key
        if (!string.IsNullOrEmpty(entity.PrimaryKeyIndexName)) {
          var pkIndex = entity.Indices.FirstOrDefault(i => i.Name == entity.PrimaryKeyIndexName);
          if (pkIndex != null && pkIndex.MemberFieldNames.Length > 0) {
            primaryKeyFieldNames.UnionWith(pkIndex.MemberFieldNames);
            if (pkIndex.MemberFieldNames.Length == 1) {
              sb.AppendLine($"        entity.HasKey(e => e.{pkIndex.MemberFieldNames[0]});");
            } else {
              string keyFields = string.Join(", ", pkIndex.MemberFieldNames.Select(f => $"e.{f}"));
              sb.AppendLine($"        entity.HasKey(e => new {{ {keyFields} }});");
            }
          }
        }

        // Non-PK indices
        foreach (var index in entity.Indices.Where(i => i.Name != entity.PrimaryKeyIndexName)) {
          string indexExpr = index.MemberFieldNames.Length == 1
            ? $"e => e.{index.MemberFieldNames[0]}"
            : $"e => new {{ {string.Join(", ", index.MemberFieldNames.Select(f => $"e.{f}"))} }}";
          string uniquePart = index.Unique ? ".IsUnique()" : "";
          sb.AppendLine($"        entity.HasIndex({indexExpr}){uniquePart}.HasDatabaseName(\"{index.Name}\");");
        }

        // Required / max-length constraints from fields
        foreach (var field in entity.Fields) {
          if (field.Required) {
            sb.AppendLine($"        entity.Property(e => e.{field.Name}).IsRequired();");
          } else {
            sb.AppendLine($"        entity.Property(e => e.{field.Name}).IsRequired(false);");
          }
          if (field.MaxLength > 0) {
            sb.AppendLine($"        entity.Property(e => e.{field.Name}).HasMaxLength({field.MaxLength});");
          }
          if (field.DbGeneratedIdentity) {
            sb.AppendLine($"        entity.Property(e => e.{field.Name}).ValueGeneratedOnAdd().UseIdentityColumn();");
          } else if (primaryKeyFieldNames.Contains(field.Name)) {
            sb.AppendLine($"        entity.Property(e => e.{field.Name}).ValueGeneratedNever();");
          }
        }

        sb.AppendLine("      });");
      }

      // Relations
      foreach (var rel in schemaRoot.Relations) {
        // Resolve FK fields from the foreign entity's index or direct field
        string[] fkFields = Array.Empty<string>();
        if (!string.IsNullOrEmpty(rel.ForeignKeyIndexName) &&
            entityDict.TryGetValue(rel.ForeignEntityName, out var foreignEntity)) {
          var fkIndex = foreignEntity.Indices.FirstOrDefault(i => i.Name == rel.ForeignKeyIndexName);
          fkFields = fkIndex != null
            ? fkIndex.MemberFieldNames
            : foreignEntity.Fields.Any(f => f.Name == rel.ForeignKeyIndexName)
              ? new[] { rel.ForeignKeyIndexName }
              : Array.Empty<string>();
        }

        string fkExpr = fkFields.Length == 1
          ? $"e => e.{fkFields[0]}"
          : fkFields.Length > 1
            ? $"e => new {{ {string.Join(", ", fkFields.Select(f => $"e.{f}"))} }}"
            : $"\"{rel.ForeignKeyIndexName}\"";

        string withSide = rel.ForeignEntityIsMultiple ? ".WithMany()" : ".WithOne()";
        string hasForeignKey = rel.ForeignEntityIsMultiple
          ? $".HasForeignKey({fkExpr})"
          : $".HasForeignKey<{rel.ForeignEntityName}>({fkExpr})";
        string deleteBehavior = rel.CascadeDelete ? "DeleteBehavior.Cascade" : "DeleteBehavior.Restrict";
        string isRequired = (!rel.PrimaryEntityIsOptional).ToString().ToLower();

        sb.AppendLine();
        sb.AppendLine($"      // {rel.Name}");
        sb.AppendLine($"      modelBuilder.Entity<{rel.ForeignEntityName}>()");
        sb.AppendLine($"        .HasOne<{rel.PrimaryEntityName}>()");
        sb.AppendLine($"        {withSide}");
        sb.AppendLine($"        {hasForeignKey}");
        sb.AppendLine($"        .IsRequired({isRequired})");
        sb.AppendLine($"        .OnDelete({deleteBehavior});");
      }

      sb.AppendLine("    }");
      sb.AppendLine("  }");
      sb.AppendLine("}");
      return sb.ToString();
    }
  }
}
