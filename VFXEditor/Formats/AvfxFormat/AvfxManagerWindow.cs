using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Data;
using VfxEditor.Data.Command;
using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Select.Formats;
using VfxEditor.Utils;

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
                }
                UiUtils.Tooltip( "Load a blank VFX into the current document, replacing its contents" );
                using( ImRaii.Disabled( ActiveDocument == null ) ) {
                    if( ImGui.MenuItem( "Weapon" ) ) ActiveDocument?.OpenTemplate( "default_weapon.avfx" );
                }
                UiUtils.Tooltip( "Load a basic weapon VFX into the current document, replacing its contents" );
                ImGui.EndMenu();
            }

            if( ImGui.BeginMenu( "Convert Textures" ) ) {
                using( ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing ) ) {
                    ImGui.SetNextItemWidth( 150 );
                    if( ImGui.InputText( "##Prefix", ref Plugin.Configuration.CustomPathPrefix, 255 ) ) Plugin.Configuration.Save();
                    UiUtils.Tooltip( "The start of the new texture paths, such as \"vfx/custom/\"" );

                    ImGui.SameLine();
                    if( ImGui.Button( "Apply" ) ) {
                        foreach( var file in Documents.Where( x => x.File != null ).Select( x => x.File ) ) {
                            var commands = new List<ICommand>();
                            file.TextureView.Group.Items.ForEach( x => x.ConvertToCustom( commands ) );
                            file.Command.AddAndExecute( new CompoundCommand( commands ) );
                        }
                    }
                    UiUtils.Tooltip( "Copy the game textures used by all open VFXs to new paths with this prefix, so that they can be edited without affecting other VFXs" );
                }
                ImGui.EndMenu();
            }

            using( var disabled = ImRaii.Disabled( ActiveFile == null ) ) {
                if( ImGui.MenuItem( "Clean Up" ) ) ActiveFile?.Cleanup();
            }
            UiUtils.Tooltip( "Remove all nodes which aren't being used by the current VFX" );
        }

        public void Import( string path ) => ActiveDocument?.Import( path );
    }
}