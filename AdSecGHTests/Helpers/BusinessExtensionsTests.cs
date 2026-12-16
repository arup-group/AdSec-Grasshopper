using System;
using System.Collections;
using System.Linq;

using AdSecCore.Builders;
using AdSecCore.Functions;

using AdSecGH.Components;
using AdSecGH.Parameters;

using Grasshopper.Kernel;

using Moq;

using Oasys.AdSec;

using Oasys.GH.Helpers;

using OasysUnits;

using Xunit;

namespace AdSecGHTests.Helpers {
  [Collection("GrasshopperFixture collection")]
  public class BusinessExtensionsTests {
    private class CapturedData {
      public object[] ItemData { get; } = new object[7];
      public object[] ListData { get; } = new object[7];
    }

    private static SlsResult CreateComputedSlsResult() {
      var component = new SlsResult();
      component.BusinessComponent.SolutionInput.Value = new SolutionBuilder().Build();
      component.BusinessComponent.LoadInput.Value = ILoad.Create(
        Force.FromKilonewtons(100),
        Moment.FromKilonewtonMeters(100),
        Moment.Zero);
      component.BusinessComponent.Compute();
      return component;
    }

    private static Mock<IGH_DataAccess> CreateDataAccess(CapturedData capturedData) {
      var dataAccess = new Mock<IGH_DataAccess>();

      dataAccess.Setup(x => x.SetData(It.IsAny<int>(), It.IsAny<object>()))
        .Callback<int, object>((index, value) => capturedData.ItemData[index] = value)
        .Returns(true);

      dataAccess.Setup(x => x.SetDataList(It.IsAny<int>(), It.IsAny<IEnumerable>()))
        .Callback<int, IEnumerable>((index, value) => capturedData.ListData[index] = value)
        .Returns(true);

      return dataAccess;
    }

    [Fact]
    public void CrackParameter_ShouldReturnNull_WhenValueIsNull() {
      var component = CreateComputedSlsResult();
      component.BusinessComponent.MaximumCrackOutput.Value = null;
      var capturedData = new CapturedData();
      Mock<IGH_DataAccess> dataAccess = CreateDataAccess(capturedData);

      component.BusinessComponent.SetOutputValues(component, dataAccess.Object);

      Assert.Null(capturedData.ItemData[2]);
    }

    [Fact]
    public void CrackParameter_ShouldCreateAdSecCrackGoo_WhenValueIsValid() {
      var component = CreateComputedSlsResult();
      var expected = component.BusinessComponent.MaximumCrackOutput.Value;
      var capturedData = new CapturedData();
      Mock<IGH_DataAccess> dataAccess = CreateDataAccess(capturedData);

      component.BusinessComponent.SetOutputValues(component, dataAccess.Object);

      var result = Assert.IsType<AdSecCrackGoo>(capturedData.ItemData[2]);
      Assert.Equal(expected, result.Value);
    }

    [Fact]
    public void CrackArrayParameter_ShouldReturnEmptyList_WhenValueIsNull() {
      var component = CreateComputedSlsResult();
      component.BusinessComponent.CrackOutput.Value = null;
      var capturedData = new CapturedData();
      Mock<IGH_DataAccess> dataAccess = CreateDataAccess(capturedData);

      component.BusinessComponent.SetOutputValues(component, dataAccess.Object);

      var result = Assert.IsAssignableFrom<IEnumerable>(capturedData.ListData[1]);
      Assert.Empty(result.Cast<object>());
    }

    [Fact]
    public void CrackArrayParameter_ShouldReturnEmptyList_WhenValueIsEmpty() {
      var component = CreateComputedSlsResult();
      component.BusinessComponent.CrackOutput.Value = new CrackLoad[0];
      var capturedData = new CapturedData();
      Mock<IGH_DataAccess> dataAccess = CreateDataAccess(capturedData);

      component.BusinessComponent.SetOutputValues(component, dataAccess.Object);

      var result = Assert.IsAssignableFrom<IEnumerable>(capturedData.ListData[1]);
      Assert.Empty(result.Cast<object>());
    }

    [Fact]
    public void CrackArrayParameter_ShouldCreateGooForEachValidCrack() {
      var component = CreateComputedSlsResult();
      var capturedData = new CapturedData();
      Mock<IGH_DataAccess> dataAccess = CreateDataAccess(capturedData);

      component.BusinessComponent.SetOutputValues(component, dataAccess.Object);

      var result = Assert.IsAssignableFrom<IEnumerable>(capturedData.ListData[1]);
      var cracks = result.Cast<AdSecCrackGoo>().ToList();
      Assert.Equal(component.BusinessComponent.CrackOutput.Value.Length, cracks.Count);
      Assert.All(cracks, crack => Assert.True(crack.IsValidCrack()));
    }
  }
}
