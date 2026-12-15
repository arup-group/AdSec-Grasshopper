using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

using AdSecCore.Builders;
using AdSecCore.Functions;

using AdSecGH.Helpers;
using AdSecGH.Parameters;

using Grasshopper.Kernel.Types;

using Rhino.Geometry;

using Xunit;

namespace AdSecGHTests.Parameters {
  [Collection("GrasshopperFixture collection")]
  [SuppressMessage("Major Bug", "S4143:Collection elements should not be replaced unconditionally",
    Justification = "<Pending>")]
  public class AdSecFailureSurfaceGooTests {
    private readonly AdSecFailureSurfaceGoo _testGoo;
    private static SectionSolution Solution { get; set; }

    public AdSecFailureSurfaceGooTests() {
      Solution ??= new SolutionBuilder().Build();
      var loadSurface = new LoadSurfaceDesign() {
        LoadSurface = Solution.Strength.GetFailureSurface(),
        Planes = new SectionPlanes { PreviewPlane = OasysPlane.PlaneXY }
      };
      _testGoo = new AdSecFailureSurfaceGoo(loadSurface);
    }

    // Verifies the LoadSurfaceDesign constructor builds a valid mesh and retains its source design.
    [Fact]
    public void Constructor_FromLoadSurfaceDesign_CreatesValidMeshAndRetainsDesign() {
      var result = new AdSecFailureSurfaceGoo(_testGoo.FailureSurface);

      Assert.True(result.Value.IsValid);
      Assert.Same(_testGoo.FailureSurface, result.FailureSurface);
    }

    // Verifies the constructor uses a supplied mesh and retains the supplied AdSec load surface.
    [Fact]
    public void Constructor_WithProvidedMesh_RetainsMeshAndLoadSurface() {
      var loadSurface = _testGoo.FailureSurface.LoadSurface;
      var mesh = _testGoo.Value.DuplicateMesh();
      var result = new AdSecFailureSurfaceGoo(loadSurface, Plane.WorldXY, mesh);

      Assert.Same(mesh, result.Value);
      Assert.Same(loadSurface, result.FailureSurface.LoadSurface);
    }

    // Verifies the explicit constructor generates a mesh when no mesh is supplied.
    [Fact]
    public void Constructor_WithoutProvidedMesh_GeneratesMeshFromLoadSurface() {
      var result = new AdSecFailureSurfaceGoo(_testGoo.FailureSurface.LoadSurface, Plane.WorldXY, null);

      Assert.True(result.Value.IsValid);
      Assert.Equal(_testGoo.Value.Vertices.Count, result.Value.Vertices.Count);
      Assert.Equal(_testGoo.Value.Faces.Count, result.Value.Faces.Count);
    }

    // Verifies the Boundingbox and ClippingBox properties use the current mesh bounds.
    [Fact]
    public void BoundingboxAndClippingBox_ReturnCurrentMeshBounds() {
      var expected = _testGoo.Value.GetBoundingBox(false);

      Assert.Equal(expected, _testGoo.Boundingbox);
      Assert.Equal(expected, _testGoo.ClippingBox);
    }

    // Verifies the preview axis diagram lines follow the expected local-axis orientation.
    [Fact]
    public void PreviewAxes_UseExpectedLocalAxisDirections() {
      var posX = GetPrivateField<Line>(_testGoo, "_previewPosXaxis");
      var posY = GetPrivateField<Line>(_testGoo, "_previewPosYaxis");
      var posZ = GetPrivateField<Line>(_testGoo, "_previewPosZaxis");
      var negX = GetPrivateField<Line>(_testGoo, "_previewNegXaxis");
      var negY = GetPrivateField<Line>(_testGoo, "_previewNegYaxis");
      var negZ = GetPrivateField<Line>(_testGoo, "_previewNegZaxis");

      Assert.Equal(1, posX.Direction.IsParallelTo(Vector3d.ZAxis));
      Assert.Equal(1, posY.Direction.IsParallelTo(Vector3d.XAxis));
      Assert.Equal(1, posZ.Direction.IsParallelTo(Vector3d.YAxis));
      Assert.Equal(-1, negX.Direction.IsParallelTo(Vector3d.ZAxis));
      Assert.Equal(-1, negY.Direction.IsParallelTo(Vector3d.XAxis));
      Assert.Equal(-1, negZ.Direction.IsParallelTo(Vector3d.YAxis));
    }

    // Verifies GetBoundingBox returns an empty box when the goo has no mesh value.
    [Fact]
    public void UnsetLocalPlaneUsesGeometryPlaneForMeshAndLabels() {
      var global = Plane.WorldXY;
      var surface = Solution.Strength.GetFailureSurface();
      var fallback = new AdSecFailureSurfaceGoo(new LoadSurfaceDesign {
        LoadSurface = surface,
        Planes = new SectionPlanes { GeometryPlane = global.ToOasys(), PreviewPlane = Plane.Unset.ToOasys() }
      });
      var explicitPlane = new AdSecFailureSurfaceGoo(new LoadSurfaceDesign {
        LoadSurface = surface,
        Planes = new SectionPlanes { PreviewPlane = global.ToOasys() }
      });

      Assert.True(fallback.Boundingbox.IsValid);
      Assert.Equal(explicitPlane.Boundingbox, fallback.Boundingbox);
      Assert.Equal(explicitPlane.Value.Vertices.Count, fallback.Value.Vertices.Count);
      Assert.Equal(explicitPlane.Value.Vertices[0], fallback.Value.Vertices[0]);
      Assert.NotNull(fallback._posN);
      Assert.NotNull(fallback._posMyy);
      Assert.NotNull(fallback._posMzz);
    }

    [Fact]
    public void GetBoundingBox_ReturnsEmpty_WhenValueIsNull() {
      _testGoo.Value = null;
      var result = _testGoo.GetBoundingBox(Transform.Identity);

      Assert.Equal(BoundingBox.Empty, result);
      Assert.Equal(BoundingBox.Empty, _testGoo.Boundingbox);
      Assert.Equal(BoundingBox.Empty, _testGoo.ClippingBox);
    }

    // Verifies GetBoundingBox applies the requested transform to the goo's mesh bounds.
    [Fact]
    public void GetBoundingBox_ReturnsTransformedBoundingBox_WhenValueExists() {
      var mesh = new Mesh();
      mesh.Vertices.Add(0, 0, 0);
      mesh.Vertices.Add(1, 0, 0);
      mesh.Vertices.Add(0, 1, 0);
      mesh.Faces.AddFace(0, 1, 2);
      _testGoo.Value = mesh;

      var scale = Transform.Scale(new Point3d(0, 0, 0), 2.0);

      var bbox = _testGoo.GetBoundingBox(scale);

      Assert.Equal(new Point3d(0, 0, 0), bbox.Min);
      Assert.Equal(new Point3d(2, 2, 0), bbox.Max);
    }

    // Verifies the goo rejects values from every source type.
    [Fact]
    public void CastFrom_ReturnsFalse_Always() {
      var objects = new List<object> {
        null,
        int.MaxValue,
        new object(),
      };

      foreach (object obj in objects) {
        Assert.False(_testGoo.CastFrom(obj));
      }
    }

    // Verifies CastTo supports the goo, Rhino mesh and Grasshopper mesh target types.
    [Fact]
    public void CastTo_ReturnsSupportedGooAndMeshTypes() {
      var goo = CastTo(_testGoo, typeof(AdSecFailureSurfaceGoo), out var gooSuccess);
      Assert.True(gooSuccess);
      Assert.IsType<AdSecFailureSurfaceGoo>(goo);

      var mesh = (Mesh)CastTo(_testGoo, typeof(Mesh), out var meshSuccess);
      Assert.True(meshSuccess);
      Assert.Same(_testGoo.Value, mesh);

      var ghMesh = (GH_Mesh)CastTo(_testGoo, typeof(GH_Mesh), out var ghMeshSuccess);
      Assert.True(ghMeshSuccess);
      Assert.NotNull(ghMesh);
      Assert.Equal(_testGoo.Value.Vertices.Count, ghMesh.Value.Vertices.Count);
    }

    // Verifies CastTo returns false and a null target for unsupported target types.
    [Fact]
    public void CastTo_ReturnsFalse_ForUnsupportedType() {
      var target = CastTo(_testGoo, typeof(string), out var success);
      Assert.False(success);
      Assert.Null(target);
    }

    // Verifies DuplicateGeometry returns null when the mesh is invalid.
    [Fact]
    public void DuplicateGeometry_ReturnsNull_WhenValueIsInvalid() {
      _testGoo.Value = new Mesh();
      _testGoo.Value.Faces.Clear();

      var result = _testGoo.DuplicateGeometry();

      Assert.Null(result);
    }

    // Verifies DuplicateGeometry returns a new failure-surface goo for a valid mesh.
    [Fact]
    public void DuplicateGeometry_ReturnsNewAdSecFailureSurfaceGooInstance_WhenValueIsValid() {
      var validMesh = new Mesh();
      validMesh.Vertices.Add(0, 0, 0);
      validMesh.Vertices.Add(1, 1, 0);
      validMesh.Vertices.Add(1, 0, 1);
      validMesh.Faces.AddFace(0, 1, 2);

      _testGoo.Value = validMesh;
      var result = _testGoo.DuplicateGeometry();

      Assert.NotNull(result);
      Assert.IsType<AdSecFailureSurfaceGoo>(result);
      var newGoo = (AdSecFailureSurfaceGoo)result;
      Assert.Equal(_testGoo.FailureSurface, newGoo.FailureSurface);
    }

    // Verifies Morph returns null when the mesh value is null.
    [Fact]
    public void Morph_ReturnsNull_WhenValueIsNull() {
      _testGoo.Value = null;
      var result = _testGoo.Morph(new TestSpaceMorph());
      Assert.Null(result);
    }

    // Verifies Morph returns null when the mesh is invalid.
    [Fact]
    public void Morph_ReturnsNull_WhenValueIsInvalid() {
      var invalidMesh = new Mesh();
      invalidMesh.Faces.Clear();
      _testGoo.Value = invalidMesh;
      var result = _testGoo.Morph(new TestSpaceMorph());
      Assert.Null(result);
    }

    // Verifies Morph transforms both the mesh and the local plane while preserving the load surface.
    [Fact]
    public void Morph_ValidValue_ReturnsModifiedAdSecFailureSurfaceGoo() {
      var xmorph = new TestSpaceMorph();
      var result = _testGoo.Morph(xmorph);

      Assert.NotNull(result);
      Assert.IsType<AdSecFailureSurfaceGoo>(result);
      var newGoo = (AdSecFailureSurfaceGoo)result;

      Assert.Equal(_testGoo.FailureSurface.Planes.PreviewPlane.Origin.X + 1, newGoo.FailureSurface.Planes.PreviewPlane.Origin.X);
      Assert.Equal(_testGoo.FailureSurface.LoadSurface, newGoo.FailureSurface.LoadSurface);

      var originalVertex = _testGoo.Value.Vertices[0];
      var newVertex = newGoo.Value.Vertices[0];
      Assert.Equal(originalVertex.X + 1, newVertex.X);
    }

    // Verifies Transform returns null when the mesh value is null.
    [Fact]
    public void Transform_ReturnsNull_WhenValueIsNull() {
      _testGoo.Value = null;
      var transform = Transform.Translation(1, 2, 3);
      var result = _testGoo.Transform(transform);
      Assert.Null(result);
    }

    // Verifies Transform returns null when the mesh is invalid.
    [Fact]
    public void Transform_ReturnsNull_WhenValueIsInvalid() {
      var mesh = new Mesh();
      mesh.Vertices.Add(0, 0, 0);
      mesh.Vertices.Add(0, 0, 0);
      mesh.Vertices.Add(0, 0, 0);
      _testGoo.Value = mesh;

      var transform = Transform.Translation(1, 0, 0);
      var result = _testGoo.Transform(transform);
      Assert.Null(result);
    }

    // Verifies Transform applies the transform to both the mesh and the local plane.
    [Fact]
    public void Transform_ReturnsTransformedAdSecFailureSurfaceGoo_WhenValueIsValid() {
      var transform = Transform.Translation(1, 0, 0);

      var newGoo = (AdSecFailureSurfaceGoo)_testGoo.Transform(transform);
      var originalVertex = _testGoo.Value.Vertices[0];
      var transformedVertex = newGoo.Value.Vertices[0];
      Assert.Equal(_testGoo.FailureSurface.Planes.PreviewPlane.Origin.X + 1, newGoo.FailureSurface.Planes.PreviewPlane.Origin.X);
      Assert.Equal(originalVertex.X + 1, transformedVertex.X, 5);
      Assert.Equal(originalVertex.Y, transformedVertex.Y, 5);
      Assert.Equal(originalVertex.Z, transformedVertex.Z, 5);
    }

    // Verifies the type metadata exposes the expected type name and description.
    [Fact]
    public void TypeMetadata_ReturnsFailureSurfaceNameAndDescription() {
      Assert.Equal("FailureSurface", _testGoo.TypeName);
      Assert.Equal("AdSec FailureSurface Parameter", _testGoo.TypeDescription);
    }

    // Verifies ToString identifies the goo as an AdSec failure surface.
    [Fact]
    public void ToString_IncludesFailureSurfaceTypeName() {
      Assert.StartsWith("AdSec FailureSurface", _testGoo.ToString());
    }

    // Verifies viewport wire drawing safely returns when the mesh is invalid.
    [Fact]
    public void DrawViewportWires_Returns_WhenValueIsInvalid() {
      _testGoo.Value = new Mesh();
      var exception = Record.Exception(() => _testGoo.DrawViewportWires(null));
      Assert.Null(exception);
    }

    private static object CastTo(AdSecFailureSurfaceGoo goo, System.Type targetType, out bool success) {
      var arguments = new object[] { null };
      var method = typeof(AdSecFailureSurfaceGoo).GetMethod(nameof(AdSecFailureSurfaceGoo.CastTo));
      success = (bool)method.MakeGenericMethod(targetType).Invoke(goo, arguments);
      return arguments[0];
    }

    private static T GetPrivateField<T>(object instance, string name) {
      var field = instance.GetType().GetField(name,
        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
      return (T)field.GetValue(instance);
    }

    private class TestSpaceMorph : SpaceMorph {
      public override Point3d MorphPoint(Point3d point) {
        return new Point3d(point.X + 1, point.Y, point.Z);
      }
    }
  }
}
