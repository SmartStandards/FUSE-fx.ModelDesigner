# Change Log

(automatically maintained using the ['KornSW-VersioningUtil'](https://github.com/KornSW/VersioningUtil))



## Upcoming Changes

 - New Feature: library `FUSE-fx.ModelDesigner.Core` with the model logic of the app (`ModelDesignerService`, `ModelDesignerSettings` incl. `FromFile` for `GenerationSettings.json`); the WinForms app uses it, the generated code stays the same
 - New Feature: option `DataStoreKind.InMemory`: instead of DbContext and EfDataStore the generation writes `{Schema}InMemoryDataStore` on `InMemoryDataStore` of FUSE-fx.RepositoryContract (no database)
 - New Feature: hosting in an ASP.NET Core application: `services.AddModelDesigner(settings)` and `app.UseModelDesigner(options)` (frontend below a path, interface `api/model`, `api/generate-code`, `api/model-from-code`; only for this machine, changes need the header `X-ModelDesigner`)
 - New Feature: the frontend loads, saves (with versions) and generates through that interface when it does not run in WebView2; bar with file, kind of the data store and the generation; the build runs below any path (no `<base href="/">`, `homepage: "."`)



## v 1.0.0
released **2026-05-28**, including:
 - Moved to .NET 10 (**MVP** state reached!)



## v 0.3.3
released **2026-04-16**, including:
 - new revision without significant changes



## v 0.3.2
released **2026-04-16**, including:
 - new revision without significant changes



## v 0.3.1
released **2026-03-10**, including:
 - Fix: DefaultDoc can be root



## v 0.3.0
released **2026-03-06**, including:
 - **breaking Change**: standardized Hosting-Registration-Routes for Endpoints



## v 0.2.7
released **2025-11-27**, including:
 - Package-Updates and further development of UserManagement module



## v 0.2.6
released **2025-10-28**, including:
 - new revision without significant changes



## v 0.2.5
released **2025-10-27**, including:
 - Fix: Placeholder '_PUBLIC_PATH_' within embedded js-Files will now correctly be replaced on-demand while serving the filestream



## v 0.2.4
released **2025-10-10**, including:
 - new revision without significant changes



## v 0.2.3
released **2025-09-26**, including:
 - new revision without significant changes



## v 0.2.2
released **2025-06-10**, including:
 - new revision without significant changes



## v 0.2.1
released **2025-06-03**, including:
 - new revision without significant changes



## v 0.2.0
released **2025-06-03**, including:
 - **new Feature**: Removed .NET 46 and enabled .NET 8.0 Target



## v 0.1.2
released **2025-05-28**, including:
 - new revision without significant changes



## v 0.1.1
released **2025-04-03**, including:
 - second poc



## v 0.1.0
 * first poc
