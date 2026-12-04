using System;
using System.Drawing;
using System.Linq;

using AdSecCore.Functions;

using Grasshopper;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Special;

using Rhino.Geometry;

namespace AdSecGH.Helpers {
  public interface IGrasshopperDocumentContext {
    void AddObject(object obj, bool recordUndo = false);
  }

  public class GrasshopperDocumentContext : IGrasshopperDocumentContext {
    public void AddObject(object obj, bool recordUndo = false) {
      Instances.ActiveCanvas.Document.AddObject((IGH_DocumentObject)obj, recordUndo);
    }
  }

  public static class RhinoHelper {
    public static GH_Panel CreatePanel(IGH_Attributes attributes, string text) {
      var panel = new GH_Panel();
      panel.CreateAttributes();

      const int offset = 40;
      var attributesBounds = attributes.DocObject.Attributes.Bounds;
      var panelBounds = panel.Attributes.Bounds;

      panel.Attributes.Pivot = new PointF(attributesBounds.Left - panelBounds.Width - offset,
        attributesBounds.Bottom - panelBounds.Height);

      panel.UserText = text;

      return panel;
    }

    public static bool TryFitPlaneToPolyline(Polyline polyline, out Plane plane) {
      plane = Plane.Unset;
      var points = polyline.ToList();
      if (points[0].DistanceTo(points[points.Count - 1]) < 1e-6) {
        points.RemoveAt(points.Count - 1);
      }
      return Plane.FitPlaneToPoints(points, out plane) == PlaneFitResult.Success;
    }

    internal static Transform GlobalToLocal(SectionPlanes planes) {
      var global = planes.GeometryPlane.ToGh();
      if (!global.IsValid) {
        throw new ArgumentException("Cannot transform section geometry without a valid geometry plane.", nameof(planes));
      }
      var mapToGlobal = Transform.PlaneToPlane(Plane.WorldYZ, global);
      var globalToLocal = Transform.PlaneToPlane(global, planes.ResolvePreviewPlane());
      return globalToLocal * mapToGlobal;
    }

    public static void GlobalToLocal(this ref Point3d point, SectionPlanes planes) {
      point.Transform(GlobalToLocal(planes));
    }

    public static void GlobalToLocal(this ref Vector3d point, SectionPlanes planes) {
      point.Transform(GlobalToLocal(planes));
    }
  }
}
