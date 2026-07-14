using System.Diagnostics;
using System.Net;

namespace SchemaEditor {
  internal static class Program {
    private const string WebApiUrl = "http://127.0.0.1:5008/";

    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main(string[] args) {
      // To customize application configuration such as set high DPI settings or default font,
      // see https://aka.ms/applicationconfiguration.
      ApplicationConfiguration.Initialize();

      string? filePath = args.Length > 0 ? args[0] : null;
      if (!string.IsNullOrEmpty(filePath)) {
        SchemaEditor.SchemaJsonFilePath = filePath;
      }
      SchemaEditor.WebApiBaseUrl = WebApiUrl;

      Process? webApiProcess = null;

      try {
        webApiProcess = StartWebApiProcess();
        WaitForWebApi();

        Application.Run(new Form1());
      } catch (Exception ex) {
        MessageBox.Show(ex.Message, "Startup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
      } finally {
        StopWebApiProcess(webApiProcess);
      }

    }

    private static Process StartWebApiProcess() {
      string webApiExecutablePath = ResolveWebApiExecutablePath();

      ProcessStartInfo startInfo = new() {
        FileName = webApiExecutablePath,
        WorkingDirectory = Path.GetDirectoryName(webApiExecutablePath)!,
        UseShellExecute = false,
        CreateNoWindow = true
      };

      startInfo.Environment["ASPNETCORE_URLS"] = WebApiUrl.TrimEnd('/');

      return Process.Start(startInfo)
        ?? throw new InvalidOperationException("The WebApi process could not be started.");
    }

    private static void WaitForWebApi() {
      using HttpClient client = new() {
        Timeout = TimeSpan.FromSeconds(1)
      };

      DateTime timeoutAt = DateTime.UtcNow.AddSeconds(15);

      while (DateTime.UtcNow < timeoutAt) {
        try {
          using HttpResponseMessage response = client.GetAsync(WebApiUrl).GetAwaiter().GetResult();
          if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotFound) {
            return;
          }
        } catch {
        }

        Thread.Sleep(250);
      }

      throw new TimeoutException($"The WebApi did not become ready at {WebApiUrl}.");
    }

    private static void StopWebApiProcess(Process? webApiProcess) {
      if (webApiProcess == null || webApiProcess.HasExited) {
        return;
      }

      try {
        webApiProcess.Kill(true);
        webApiProcess.WaitForExit(5000);
      } catch {
      }
    }

    private static string ResolveWebApiExecutablePath() {
      DirectoryInfo? baseDirectory = new DirectoryInfo(AppContext.BaseDirectory);
      string configurationName = baseDirectory.Parent?.Name
        ?? throw new InvalidOperationException("The current build configuration could not be determined.");

      DirectoryInfo? appProjectDirectory = baseDirectory.Parent?.Parent?.Parent;
      DirectoryInfo? solutionDirectory = appProjectDirectory?.Parent;

      if (solutionDirectory == null) {
        throw new InvalidOperationException("The solution directory could not be determined.");
      }

      string webApiExecutablePath = Path.Combine(
        solutionDirectory.FullName,
        "FUSE-fx.ModelDesigner.WebApi",
        "bin",
        configurationName,
        "net10.0",
        "FUSE-fx.ModelDesigner.WebApi.exe"
      );

      if (!File.Exists(webApiExecutablePath)) {
        throw new FileNotFoundException("The WebApi executable was not found.", webApiExecutablePath);
      }

      return webApiExecutablePath;
    }
  }
}