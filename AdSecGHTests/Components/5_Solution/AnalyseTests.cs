using System.Linq;

using AdSecCore.Builders;
using AdSecCore.Functions;

using AdSecGH;
using AdSecGH.Components;
using AdSecGH.Helpers;
using AdSecGH.Parameters;
using AdSecGH.Properties;

using AdSecGHTests.Helpers;

using Grasshopper.Kernel;

using Oasys.AdSec;
using Oasys.AdSec.DesignCode;
using Oasys.AdSec.StandardMaterials;
using Oasys.GH.Helpers;

using Rhino.Geometry;

using Xunit;

namespace AdSecGHTests.Components {
  [Collection("GrasshopperFixture collection")]
  public class AnalyseTests {
    private readonly AdSecSectionGoo adSecSectionGoo;
    private static Analyse component;
    private readonly IDesignCode designCode = IS456.Edition_2000;
    private readonly ISection Section;

    public AnalyseTests() {
      if (component == null) {
        component = new Analyse();

        var singleBars = new BuilderSingleBar().WithSize(2).AtPosition(Geometry.Zero()).Build();
        Section = new SectionBuilder().WithWidth(40).CreateSquareSection().WithReinforcementGroup(singleBars).Build();

        var secSection = new AdSecSection(Section, designCode, "", "", Plane.WorldXY);
        adSecSectionGoo = new AdSecSectionGoo(secSection);
        component.SetInputParamAt(0, adSecSectionGoo);

        ComponentTesting.ComputeOutputs(component);
      }
    }

    [Fact]
    public void ShouldReuseThePlaneFromTheInput() {
      var adSecFailureSurfaceGoo = component.GetValue<AdSecFailureSurfaceGoo>(1);
      Assert.Equal(OasysPlane.PlaneXY, adSecFailureSurfaceGoo.FailureSurface.Planes.PreviewPlane);
    }

    [Fact]
    public void AnalysisPreservesGeometryPlaneWhenLocalPlaneIsUnset() {
      var design = new SolutionBuilder().Build().SectionDesign;
      design.Planes.GeometryPlane = Plane.WorldXY.ToOasys();
      design.Planes.PreviewPlane = Plane.Unset.ToOasys();
      var analyse = new Analyse();
      analyse.SetInputParamAt(0, new AdSecSectionGoo(new AdSecSection(design)));
      ComponentTesting.ComputeOutputs(analyse);

      Assert.Empty(analyse.RuntimeMessages(GH_RuntimeMessageLevel.Error));
      var surface = analyse.GetValue<AdSecFailureSurfaceGoo>(1);
      Assert.Equal(design.Planes.GeometryPlane, surface.FailureSurface.Planes.GeometryPlane);
      Assert.True(surface.Boundingbox.IsValid);
      Assert.NotNull(surface._posN);
    }

    [Fact]
    public void PerimeterWithoutPlaneProducesFailureSurfaceAtBoundaryPlane() {
      var boundaryPlane = new Plane(new Point3d(12, 23, 34), Vector3d.XAxis, Vector3d.YAxis);
      var createProfile = new CreateProfile();
      createProfile.SetSelected(0, 13);
      ComponentTestHelper.SetInput(createProfile, new Rectangle3d(boundaryPlane, 300, 600).ToNurbsCurve());
      ComponentTestHelper.ComputeData(createProfile);
      var profile = (AdSecProfileGoo)ComponentTestHelper.GetOutput(createProfile);

      var createSection = new CreateSection();
      createSection.SetInputParamAt(0, profile);
      createSection.SetInputParamAt(1, new AdSecMaterialGoo(new MaterialDesign {
        Material = Steel.AS4100.Edition_1998.AS1163_C250,
        DesignCode = new DesignCode { IDesignCode = IS456.Edition_2000 },
      }));
      ComponentTesting.ComputeOutputs(createSection);
      Assert.Empty(createSection.RuntimeMessages(GH_RuntimeMessageLevel.Error));

      var analyse = new Analyse();
      analyse.SetInputParamAt(0, createSection.GetValue<AdSecSectionGoo>(0));
      ComponentTesting.ComputeOutputs(analyse);
      Assert.Empty(analyse.RuntimeMessages(GH_RuntimeMessageLevel.Error));

      var surface = analyse.GetValue<AdSecFailureSurfaceGoo>(1);
      Assert.True(profile.Value.Planes.PreviewPlane.ToGh().EpsilonEquals(surface.FailureSurface.Planes.ResolvePreviewPlane(), 1e-10));
      Assert.True(surface.Value.Vertices.Count > 0);
      Assert.Equal(surface.FailureSurface.LoadSurface.Vertices.Count(), surface.Value.Vertices.Count);
      var explicitSurface = new AdSecFailureSurfaceGoo(new LoadSurfaceDesign {
        LoadSurface = surface.FailureSurface.LoadSurface,
        Planes = new SectionPlanes { PreviewPlane = profile.Value.Planes.PreviewPlane },
      });
      Assert.True(surface.Value.IsValidWithLog(out string log), log);
      Assert.True(explicitSurface.Value.IsValid);
      Assert.Equal(explicitSurface.Boundingbox, surface.Boundingbox);
      Assert.True(surface.Value.Faces.Count > 0);
      Assert.True(surface.Boundingbox.IsValid);
      Assert.NotNull(surface._posN);
    }

    [Fact]
    public void AllMessageShouldBeClearedOnCompute() {
      component.BusinessComponent.WarningMessages.Add("Test");
      component.BusinessComponent.ErrorMessages.Add("Test");
      component.BusinessComponent.RemarkMessages.Add("Test");
      ComponentTesting.ComputeOutputs(component);
      Assert.Empty(component.RuntimeMessages(GH_RuntimeMessageLevel.Warning));
      Assert.Empty(component.RuntimeMessages(GH_RuntimeMessageLevel.Error));
      Assert.Empty(component.RuntimeMessages(GH_RuntimeMessageLevel.Remark));

    }

    [Fact]
    public void ShouldHaveOneInput() {
      Assert.Single(component.Params.Input);
    }

    [Fact]
    public void ShouldHaveTwoOutputs() {
      Assert.Equal(2, component.Params.Output.Count);
    }

    [Fact]
    public void ShouldHaveNoErrors() {
      Assert.Empty(component.RuntimeMessages(GH_RuntimeMessageLevel.Error));
    }

    [Fact]
    public void ShouldHavePluginInfoReferenced() {
      Assert.Equal(PluginInfo.Instance, component.PluginInfo);
    }

    [Fact]
    public void ShouldHaveIconReferenced() {
      Assert.True(component.MatchesExpectedIcon(Resources.Solution));
    }
  }
}
