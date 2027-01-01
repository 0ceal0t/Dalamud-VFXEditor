using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.FileManager.Interfaces;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Export.Categories {
    public class ExportDialogCategory {
        public readonly IFileManager Manager;

        private bool ExportAll = false;
        private readonly Dictionary<IFileDocument, bool> ToExport = [];

        public ExportDialogCategory( IFileManager manager ) {
            Manager = manager;
        }

        public void Draw() {
            var id = Manager.GetId();
            using var _ = ImRaii.PushId( id );

            if( ImGui.Checkbox( "##All", ref ExportAll ) ) {
                foreach( var key in ToExport.Keys ) ToExport[key] = ExportAll;
            }

            ImGui.SameLine();
            var selectedCount = GetItemsToExport().Count();
            var totalCount = Manager.GetDocuments().Count( x => x.CanExport() );
            using var color = ImRaii.PushColor( ImGuiCol.Text, selectedCount == totalCount ? UiUtils.PARSED_GREEN : UiUtils.YELLOW_ACCENT, selectedCount > 0 );
            if( ImGui.CollapsingHeader( $"{id} [{selectedCount}/{totalCount}]###{id}" ) ) {
                color.Pop();

                using var indent = ImRaii.PushIndent();

                var items = Manager.GetDocuments();
                if( !items.Any() ) return;

                using var table = ImRaii.Table( "##Table", 3, ImGuiTableFlags.RowBg | ImGuiTableFlags.NoSavedSettings );
                if( !table ) return;

                ImGui.TableSetupColumn( "##Check", ImGuiTableColumnFlags.WidthFixed, 20 );
                ImGui.TableSetupColumn( "##Source", ImGuiTableColumnFlags.WidthStretch );
                ImGui.TableSetupColumn( "##Replace", ImGuiTableColumnFlags.WidthStretch );

                var idx = 0;
                foreach( var item in items ) {
                    using var __ = ImRaii.PushId( idx );

                    using var disabled = ImRaii.Disabled( !item.CanExport() );

                    var isChecked = DoExport( item );

                    ImGui.TableNextRow();

                    ImGui.TableNextColumn();
                    if( ImGui.Checkbox( "##Check", ref isChecked ) ) {
                        if( !isChecked && ExportAll ) ExportAll = false;
                    }

                    ImGui.TableNextColumn();
                    ImGui.Text( item.GetExportSource() );

                    ImGui.TableNextColumn();
                    ImGui.Text( item.GetExportReplace() );

                    ToExport[item] = isChecked;

                    idx++;
                }
            }
        }

        public IEnumerable<IFileDocument> GetItemsToExport() => Manager.GetDocuments().Where( DoExport );

        public void Reset() => ToExport.Clear();

        public void RemoveDocument( IFileDocument document ) => ToExport.Remove( document );

        private bool DoExport( IFileDocument item ) => item.CanExport() && ( ToExport.TryGetValue( item, out var _checked ) ? _checked : ExportAll );

        public void WorkspaceImport( Dictionary<string, string> files, Dictionary<IFileManager, HashSet<IFileDocument>> existingDocuments ) {
            if( !files.TryGetValue( Manager.GetId(), out var data ) ) return;
            var indexes = JsonConvert.DeserializeObject<int[]>( data );
            if( indexes == null ) return;
            // When appending, new documents aren't always at the end since they can be added to any of the open windows
            var existing = existingDocuments.GetValueOrDefault( Manager );
            var documents = Manager.GetDocuments().Where( x => existing?.Contains( x ) != true ).ToList();
            foreach( var index in indexes ) {
                // Documents whose files failed to load are skipped, so an index may no longer exist
                if( index >= 0 && index < documents.Count ) ToExport[documents[index]] = true;
            }
        }

        public void WorkspaceExport( Dictionary<string, string> files ) {
            var indexes = new List<int>();
            // Indexes need to match the documents which will exist once the workspace is loaded again
            foreach( var (item, idx) in Manager.GetDocuments().Where( x => x.CanSaveToWorkspace() ).WithIndex() ) {
                if( DoExport( item ) ) indexes.Add( idx );
            }
            files[Manager.GetId()] = JsonConvert.SerializeObject( indexes.ToArray() );
        }
    }
}