using Dalamud.Bindings.ImGui;
using System.IO;
using System.Numerics;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.SklbFormat {
    public partial class SklbDocument : FileManagerHavokDocument<SklbFile> {
        public SklbDocument( SklbManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override SklbFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, HkxTemp, Plugin.State != WorkspaceState.Loading, verify );

        protected override void DrawExtraColumn() {
            var space = ImGui.GetContentRegionAvail();
            ImGui.SetCursorPosX( ImGui.GetCursorPosX() + ( space.X - 30 ) );
            Plugin.TrackerManager.Sklb.DrawEye( new Vector2( 30, ImGui.GetFrameHeight() * 2 + ImGui.GetStyle().ItemSpacing.Y ) );
        }
    }
}