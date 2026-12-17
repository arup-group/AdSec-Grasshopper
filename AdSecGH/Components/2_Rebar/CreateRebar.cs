using System;
using System.Drawing;

using AdSecCore.Functions;

using AdSecGH.Properties;

using GH_IO.Serialization;

using Grasshopper.Kernel;

using Oasys.GH.Helpers;

using OasysGH;
using OasysGH.Units.Helpers;

using OasysUnits.Units;

using CreateRebarFunction = AdSecCore.Functions.CreateRebarFunction;

namespace AdSecGH.Components {
  public class CreateRebar : DropdownAdapter<CreateRebarFunction> {
    // Keys used to persist explicit component state in GH files.
    // This avoids relying only on base dropdown serialization.
    private const string ModeKey = "Mode";
    private const string LengthUnitKey = "LengthUnit";

    public override Guid ComponentGuid => new Guid("024d241a-b6cc-4134-9f5c-ac9a6dcb2c4b");
    public override GH_Exposure Exposure => GH_Exposure.primary;
    public override OasysPluginInfo PluginInfo => AdSecGH.PluginInfo.Instance;
    protected override Bitmap Icon => Resources.Rebar;

    public override void SetSelected(int i, int j) {
      // Keep UI selection in sync with the internal selected item cache.
      _selectedItems[i] = _dropDownItems[i][j];

      // Dropdown index 0 is the rebar mode (Single/Bundle).
      if (i == 0) {
        BusinessComponent.SetMode(UpdateMode());
      }

      // Always re-apply local units after any dropdown change.
      SetLocalUnits();

      // Refresh GH UI (inputs can change with mode).
      base.UpdateUI();
    }

    protected override void UpdateUIFromSelectedItems() {
      // Re-apply state from selected items when GH restores component UI.
      // This is required so business logic matches the restored dropdown text.
      if (_selectedItems.Count > 0) {
        BusinessComponent.SetMode(UpdateMode());
      }

      SetLocalUnits();
      base.UpdateUIFromSelectedItems();
    }

    public override bool Read(GH_IReader reader) {
      // Let base class restore its data first.
      var result = base.Read(reader);

      // Explicitly restore mode to guarantee correct behavior after file load.
      string mode = RebarMode.Single.ToString();
      if (reader.TryGetString(ModeKey, ref mode)) {
        BusinessComponent.SetMode((RebarMode)Enum.Parse(typeof(RebarMode), mode));
        if (_selectedItems.Count > 0) {
          _selectedItems[0] = mode;
        }
      }

      // Explicitly restore local length unit used by this component.
      string lengthUnit = string.Empty;
      if (reader.TryGetString(LengthUnitKey, ref lengthUnit)) {
        BusinessComponent.LocalLengthUnitGeometry = (LengthUnit)UnitsHelper.Parse(typeof(LengthUnit), lengthUnit);
        if (_selectedItems.Count > 1) {
          _selectedItems[1] = lengthUnit;
        }
      }

      // Ensure units are applied to function internals after deserialization.
      SetLocalUnits();
      return result;
    }

    public override bool Write(GH_IWriter writer) {
      // Persist mode and local unit explicitly for reliable round-tripping.
      writer.SetString(ModeKey, BusinessComponent.Mode.ToString());
      writer.SetString(LengthUnitKey, BusinessComponent.LocalLengthUnitGeometry.ToString());
      return base.Write(writer);
    }

    internal override void SetLocalUnits() {
      // Dropdown index 1 is the length unit; guard for early lifecycle stages.
      if (_selectedItems.Count > 1) {
        BusinessComponent.LocalLengthUnitGeometry = (LengthUnit)UnitsHelper.Parse(typeof(LengthUnit), _selectedItems[1]);
      }

      // Push local units into effective units used by parameters/compute.
      BusinessComponent.UpdateUnits();
    }

    private RebarMode UpdateMode() {
      // Parse selected mode text into enum value used by the business function.
      return (RebarMode)Enum.Parse(typeof(RebarMode), _selectedItems[0]);
    }
  }
}
