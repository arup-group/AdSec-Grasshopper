using System;

using AdSecCore.Builders;
using AdSecCore.Functions;

using AdSecGH.Parameters;

using Oasys.AdSec;

using Xunit;

namespace AdSecGHTests.Parameters {
  [Collection("GrasshopperFixture collection")]
  public class AdSecCrackGooTests {
    private static CrackLoad CreateValidCrackLoad() {
      var solution = new SolutionBuilder().Build();
      var load = ILoad.Create(
        OasysUnits.Force.FromKilonewtons(100),
        OasysUnits.Moment.FromKilonewtonMeters(100),
        OasysUnits.Moment.Zero);
      var sls = solution.Solution.Serviceability.Check(load);

      return new CrackLoad {
        Load = sls.MaximumWidthCrack,
        Plane = solution.SectionDesign.LocalPlane,
      };
    }

    [Fact]
    public void Constructor_ShouldThrowArgumentNullException_WhenCrackLoadIsNull() {
      Assert.Throws<ArgumentNullException>(() => new AdSecCrackGoo(null));
    }

    [Fact]
    public void Constructor_ShouldCreateInstance_WhenCrackLoadIsValid() {
      var crackLoad = CreateValidCrackLoad();

      var result = new AdSecCrackGoo(crackLoad);

      Assert.NotNull(result);
      Assert.Equal(crackLoad, result.Value);
    }

    [Fact]
    public void ClassMetadata_ShouldMatchExpectedValues() {
      Assert.Equal("AdSec Crack Parameter", AdSecCrackGoo.Description);
      Assert.Equal("Crack", AdSecCrackGoo.Name);
      Assert.Equal("Cr", AdSecCrackGoo.NickName);
    }
  }
}
