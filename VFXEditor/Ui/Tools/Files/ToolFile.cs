using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using FFXIVClientStructs.FFXIV.Client.System.Resource.Handle;
using System;
using System.IO;
using System.Linq;
using VfxEditor.FileManager;
using VfxEditor.Select;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Tools.Files {
    public unsafe class ToolFile {
        public readonly string FilePath;

        private string Extension => Path.GetExtension( FilePath ).TrimStart( '.' ).ToLowerInvariant();
        private bool IsLocal => Path.IsPathRooted( FilePath );

        private ToolFile( string path ) {
            FilePath = path;
        }

        public static bool IsValid( void* pointer ) => ( nint )pointer > 0x10000 && ( nint )pointer != 0x3F800000;

        public static bool TryGet( void* resource, out ToolFile file ) {
            file = null;
            if( !IsValid( resource ) ) return false;

            var path = ( ( ResourceHandle* )resource )->FileName.ToString();

            // Clean up extra penumbra stuff
            if( path.StartsWith( '|' ) ) {
                var end = path.IndexOf( '|', 1 );
                if( end > 0 ) path = path[( end + 1 )..];
            }

            if( string.IsNullOrEmpty( path ) ) return false;
            file = new( path );
            return true;
        }

        public bool Matches( string search ) => FilePath.Contains( search, StringComparison.OrdinalIgnoreCase );

        public void DrawPath() {
            using( var color = ImRaii.PushColor( ImGuiCol.Text, UiUtils.PARSED_GREEN, IsLocal ) ) {
                ImGui.TextUnformatted( FilePath );
            }
            if( ImGui.IsItemClicked() ) ImGui.SetClipboardText( FilePath );
            UiUtils.Tooltip( "Click to copy path" );
        }

        public void DrawOpen() {
            var extension = Extension;
            var group = Plugin.Groups.OfType<FileManagerGroupBase>().FirstOrDefault( x => x.Extension == extension );

            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                if( UiUtils.DisabledButton( FontAwesomeIcon.Plus.ToIconString(), group != null, small: true ) ) group.OpenSource( ToSelectResult() );
            }
            UiUtils.Tooltip( group == null ? "This file type can't be opened from here" : $"Open in a new [{group.GetId().ToLower()}] document" );
        }

        private SelectResult ToSelectResult() => IsLocal ?
            new( SelectResultType.Local, FilePath, $"[LOCAL] {FilePath}", FilePath ) :
            new( SelectResultType.GamePath, FilePath, $"[GAME] {FilePath}", FilePath );
    }
}