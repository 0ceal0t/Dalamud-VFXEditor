using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Data;
using VfxEditor.Data.Command;
using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;

namespace VfxEditor.Formats.AvfxFormat {
    public class AvfxManagerWindow : FileManagerWindow<AvfxDocument, AvfxFile> {
        public AvfxManagerWindow( AvfxManager manager ) : base( manager ) { }

        protected override AvfxDocument GetNewDocument() => new( this, NewWriteLocation );

        protected override string SelectDialogTitle => "File Select";

        protected override SelectDialog CreateSelectDialog( string title, bool isSource ) => new VfxSelectDialog( title, this, isSource );

        protected override void DrawEditMenuItems() {
            if( ImGui.BeginMenu( "Templates" ) ) {
                using( ImRaii.Disabled( ActiveDocument == null ) ) {
                    if( ImGui.MenuItem( "Blank" ) ) ActiveDocument?.OpenTemplate( "default_vfx.avfx" );
                    if( ImGui.MenuItem( "Weapon" ) ) ActiveDocument?.OpenTemplate( "default_weapon.avfx" );
                }
                ImGui.EndMenu();
            }

            if( ImGui.BeginMenu( "Convert Textures" ) ) {
                using( ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing ) ) {
                    ImGui.SetNextItemWidth( 150 );
                    if( ImGui.InputText( "##Prefix", ref Plugin.Configuration.CustomPathPrefix, 255 ) ) Plugin.Configuration.Save();

                    ImGui.SameLine();
                    if( ImGui.Button( "Apply" ) ) {
                        foreach( var file in Documents.Where( x => x.File != null ).Select( x => x.File ) ) {
                            var commands = new List<ICommand>();
                            file.TextureView.Group.Items.ForEach( x => x.ConvertToCustom( commands ) );
                            file.Command.AddAndExecute( new CompoundCommand( commands ) );
                        }
                    }
                }
                ImGui.EndMenu();
            }

            using var disabled = ImRaii.Disabled( ActiveFile == null );
            if( ImGui.MenuItem( "Clean Up" ) ) ActiveFile?.Cleanup();
        }

        public void Import( string path ) => ActiveDocument?.Import( path );
    }
}