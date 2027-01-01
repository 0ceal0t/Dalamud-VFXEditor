using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Formats.AvfxFormat.Nodes;
using VfxEditor.Ui.Interfaces;
using VfxEditor.Utils;

namespace VfxEditor.Formats.AvfxFormat.Views.Nodes {
    public interface IAvfxNodeView<T> : IUiItem where T : AvfxNode {
        public AvfxFile File { get; }
        public NodeGroup<T> Group { get; }
        public string DefaultPath { get; }

        public bool AllowNew { get; }
        public bool AllowDelete { get; }

        public T Read( BinaryReader reader, int size );

        public T GetSelected();
        public void ClearSelected();
        public void SetSelected( T selected );

        public static void DrawControls( IAvfxNodeView<T> view ) {
            var file = view.File;
            var selected = view.GetSelected();

            using( var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( 4, 4 ) ) ) {
                using var font = ImRaii.PushFont( UiBuilder.IconFont );

                if( view.AllowNew && ImGui.Button( FontAwesomeIcon.Plus.ToIconString() ) ) ImGui.OpenPopup( "NewPopup" );

                using var disabled = ImRaii.Disabled( selected == null );

                if( view.AllowDelete ) {
                    if( view.AllowNew ) ImGui.SameLine();
                    if( ImGui.Button( FontAwesomeIcon.Save.ToIconString() ) ) {
                        file.ShowExportDialog( selected );
                    }
                    UiUtils.Tooltip( "Export node" );

                    ImGui.SameLine();
                    if( ImGui.Button( FontAwesomeIcon.BookBookmark.ToIconString() ) ) {
                        AvfxFile.AddToNodeLibrary( selected );
                    }
                    UiUtils.Tooltip( "Add to node library" );

                    ImGui.SameLine();
                    if( UiUtils.RemoveButton( FontAwesomeIcon.Trash.ToIconString() ) ) {
                        CommandManager.Add( new AvfxNodeViewRemoveCommand<T>( view, view.Group, selected ) );
                    }
                }
            }

            // ===== NEW =====

            using var popup = ImRaii.Popup( "NewPopup" );
            if( !popup ) return;

            if( ImGui.Selectable( "Default" ) ) file.Import( view.DefaultPath );

            if( ImGui.Selectable( "Import" ) ) file.ShowImportDialog();

            if( selected != null && ImGui.Selectable( "Duplicate" ) ) {
                using var ms = new MemoryStream();
                using var writer = new BinaryWriter( ms );
                using var reader = new BinaryReader( ms );
                selected.Write( writer );
                reader.BaseStream.Position = 0;

                var size = ms.Length;
                file.Import( reader, ( int )size, false, string.IsNullOrEmpty( selected.Renamed ) ? null : new List<string>( [selected.Renamed] ) );
            }
        }
    }
}