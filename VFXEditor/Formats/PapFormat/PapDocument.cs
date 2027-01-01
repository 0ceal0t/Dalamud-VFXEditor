using Dalamud.Bindings.ImGui;
using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.PapFormat {
    public partial class PapDocument : FileManagerHavokDocument<PapFile> {
        public PapDocument( PapManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override PapFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, sourcePath, HkxTemp, Plugin.State != WorkspaceState.Loading, verify );

        protected override void DrawBody() {
            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 5 );
            //DrawAnimationWarning();
            base.DrawBody();
        }
    }
}