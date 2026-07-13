using UShell;

namespace FUSE_fx.ModelDesigner.WebApi {
  public class PortfolioService : IPortfolioService {
    public ModuleDescription GetModuleDescription(string moduleScopingKey) {
      throw new NotImplementedException();
    }

    public PortfolioDescription GetPortfolioDescription(string portfolioName) {
      PortfolioDescription result = new PortfolioDescription();

      result.ApplicationTitle = "Model Designer";
      result.LogoUrlLight = "";
      result.LogoUrlDark = "";
      result.LandingWorkspaceName = "editor";

      result.ModuleDescriptionUrls = new string[] {
        "modeldesigner.module.json"
      };
      return result;
    }

    public PortfolioEntry[] GetPortfolioIndex() {
      throw new NotImplementedException();
    }
  }
}
