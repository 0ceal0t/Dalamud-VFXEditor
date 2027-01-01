using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System.Numerics;
using VfxEditor.Data;
using VfxEditor.Ui;
using VfxEditor.Utils;

namespace VfxEditor.FileManager {
    public class DocumentListWindow<TDocument, TFile> : DalamudWindow where TDocument : FileManagerDocument<TFile> where TFile : FileManagerFile {
        private readonly FileManagerWindow<TDocument, TFile> Window;
        private static bool ShowSourceColumn => Plugin.Configuration.DocumentPopoutShowSource;

        public DocumentListWindow( string name, FileManagerWindow<TDocument, TFile> window ) : base( $"{name} [DOCUMENTS]##{window.WindowId}", false, new( 600, 400 ), window.WindowSystem ) {
            Window = window;
        }

        public override void DrawBody() {
            using var _ = ImRaii.PushId( "Documents" );

            if( UiUtils.IconButton( FontAwesomeIcon.Plus, "New" ) ) Window.AddDocument();

            ImGui.SameLine();
            if( ImGui.Checkbox( "Show source column", ref Plugin.Configuration.DocumentPopoutShowSource ) ) Plugin.Configuration.Save();

            using var style = ImRaii.PushStyle( ImGuiStyleVar.WindowPadding, new Vector2( 0, 0 ) );
            using var child = ImRaii.Child( "Child", new Vector2( -1 ), true );

            if( Window.Documents.Count == 0 ) { // Still allow documents to be dragged here from other windows
                ImGui.Dummy( ImGui.GetContentRegionAvail() );
                Window.Manager.DrawDragDrop( Window, null, null );
                return;
            }

            using var table = ImRaii.Table( "##Table", ShowSourceColumn ? 3 : 2, ImGuiTableFlags.RowBg | ImGuiTableFlags.NoSavedSettings );
            style.Pop();

            ImGui.TableSetupColumn( "##Column1", ImGuiTableColumnFlags.WidthStretch );
            if( ShowSourceColumn ) ImGui.TableSetupColumn( "##Column2", ImGuiTableColumnFlags.WidthStretch );
            ImGui.TableSetupColumn( "##Column3", ImGuiTableColumnFlags.WidthFixed, 25 );

            foreach( var (document, idx) in Window.Documents.WithIndex() ) {
                using var __ = ImRaii.PushId( idx );

                ImGui.TableNextRow();
                ImGui.TableNextColumn();

                var active = document == Window.ActiveDocument;
                using( var color = ImRaii.PushColor( ImGuiCol.Text, UiUtils.YELLOW_ACCENT, active ) ) {
                    ImGui.SetCursorPosX( ImGui.GetCursorPosX() + 10 );

                    if( ShowSourceColumn ) {
                        ImGui.Text( document.SourceDisplay );
                        ImGui.TableNextColumn();
                    }

                    if( ImGui.Selectable( document.DisplayName, false, ImGuiSelectableFlags.SpanAllColumns ) ) Window.SelectDocument( document );

                    ImGui.TableNextColumn();
                    if( document.Unsaved ) {
                        var pos = ImGui.GetCursorScreenPos();
                        var drawList = ImGui.GetWindowDrawList();
                        var height = ImGui.GetFrameHeightWithSpacing();

                        drawList.AddCircleFilled( pos + new Vector2( 12.5f, ( height / 2f ) - 4 ), 4, ImGui.GetColorU32( ImGuiCol.Text ) );
                    }
                }

                if( Window.Manager.DrawDragDrop( Window, document, document.DisplayName ) ) break;

                if( ImGui.IsItemClicked( ImGuiMouseButton.Right ) ) ImGui.OpenPopup( "DocumentPopup" );

                using var popup = ImRaii.Popup( "DocumentPopup" );
                if( popup ) {
                    if( UiUtils.IconSelectable( FontAwesomeIcon.Trash, "Delete" ) ) {
                        Window.RemoveDocument( document );
                        break;
                    }
                    document.DrawRename();
                }
            }
        }
    }
}