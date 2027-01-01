using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.IO;
using VfxEditor.Data.Command;
using VfxEditor.Data.Command.ListCommands;
using VfxEditor.Ui.Components.Dropdowns;

namespace VfxEditor.Formats.PhybFormat.Simulator {
    public class PhybSimulatorDropdown : CommandDropdown<PhybSimulator> {
        private readonly PhybFile File;

        public PhybSimulatorDropdown( PhybFile file, List<PhybSimulator> simulators ) :
            base( "Simulator", simulators, null, () => new PhybSimulator( file ) ) {

            File = file;
        }

        protected override void DrawControls() {
            using var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing );

            ImGui.SameLine();
            DrawNewControl( OnNew );
            ImGui.SameLine();
            DrawImportControl( "Import simulator", "PHYB simulator{.phybsim},.*", Import );
            ImGui.SameLine();
            DrawExportControl( "Export simulator", "phybsim", "ExportedSimulator", x => x.ToBytes() );
            ImGui.SameLine();
            DrawDeleteControl( OnDelete );
        }

        private void Import( byte[] data ) {
            using var ms = new MemoryStream( data );
            using var reader = new BinaryReader( ms );
            reader.ReadInt32(); // 1
            CommandManager.Add( new ListAddCommand<PhybSimulator>( Items, new PhybSimulator( File, reader, 0 ), OnChangeAction ) );
        }
    }
}