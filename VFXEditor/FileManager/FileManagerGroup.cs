using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VfxEditor.FileManager.Interfaces;
using VfxEditor.Interop.Penumbra;
using VfxEditor.Select;
using VfxEditor.Utils;

namespace VfxEditor.FileManager {
    public abstract class FileManagerGroup<M, D, F> : FileManagerGroupBase where M : FileManager<D, F> where D : FileManagerDocument<F> where F : FileManagerFile {
        public readonly List<M> Managers = [];
        public List<D> Documents => [.. Managers.SelectMany( x => x.Documents )];

        public M LastFocusedManager { get; protected set; } = null;

        private (M, D)? Dragging = null;

        public FileManagerGroup( string title, string formatName ) :
            this( title, formatName, formatName.ToLowerInvariant(), formatName, formatName ) { }

        public FileManagerGroup( string title, string formatName, string extension, string workspaceKey, string workspacePath ) :
            base( title, formatName, extension, workspaceKey, workspacePath ) {

            LastFocusedManager = AddManager();
        }

        protected abstract M GetNewManager();

        public M AddManager() {
            var newManager = GetNewManager();
            Managers.Add( newManager );
            return newManager;
        }

        public override void NewWindow() => AddManager().Show();

        public override void ToNewWindow( FileManagerBase currentManager, IFileDocument document ) {
            if( ( currentManager is M m ) && ( document is D d ) ) {
                m.RemoveDocument( d, dispose: false );
                var newManager = AddManager();
                newManager.Show();
                newManager.InsertDocument( d );
            }
        }

        public override void AddDefaultDocument() {
            Managers[0].AddDocument();
        }

        public void RemoveManager( M manager ) {
            if( Managers.Count == 1 ) return; // can't remove the last manager
            manager.Reset( false );
            Managers.Remove( manager );
            if( LastFocusedManager == manager ) LastFocusedManager = Managers[0];
            WindowSystem.RemoveWindow( manager );

            PenumbraTempMod.MarkDirty();
        }

        public override IEnumerable<IFileDocument> GetDocuments() => Managers.Select( x => x.GetDocuments() ).SelectMany( x => x );

        // ======================

        public override void WorkspaceImport( JObject meta, string loadLocation ) {
            var items = WorkspaceUtils.ReadFromMeta<WorkspaceMetaDocument>( meta, WorkspaceKey );
            if( items == null || items.Length == 0 ) return;

            var localPath = Path.Combine( loadLocation, WorkspacePath );
            foreach( var item in items ) {
                var windowIdx = item.WindowIndex ?? 0;
                while( windowIdx >= Managers.Count ) NewWindow();
                Managers[windowIdx].WorkspaceImport( item, localPath );
            }

            var windows = WorkspaceUtils.GetWindowData( meta, WorkspaceKey );
            while( ( windows?.Length - 1 ) >= Managers.Count ) NewWindow();

            foreach( var (manager, idx) in Managers.WithIndex() ) {
                manager.Show();
                // There can be more windows than were saved, if the workspace was added to one which was already open
                manager.SetMeta( idx < windows?.Length ? windows[idx] : null );
            }
        }

        public override void WorkspaceExport( Dictionary<string, string> meta, string saveLocation, Dictionary<string, WorkspaceWindow[]> windows ) {
            var rootPath = Path.Combine( saveLocation, WorkspacePath );
            Directory.CreateDirectory( rootPath );

            List<WorkspaceMetaDocument> documentMeta = [];

            var idx = 0;
            foreach( var (manager, managerIdx) in Managers.WithIndex() ) {
                foreach( var document in manager.Documents ) {
                    document.WorkspaceExport( documentMeta, rootPath, $"{FormatName}Temp{idx}.{Extension}", managerIdx );
                    idx++;
                }
            }
            WorkspaceUtils.WriteToMeta( meta, documentMeta.ToArray(), WorkspaceKey );

            windows[WorkspaceKey] = [.. Managers.Select( x => x.ToMeta() )];
        }

        // ====================

        public override void SetLastFocusedManager( FileManagerBase manager ) {
            if( manager is M m ) LastFocusedManager = m;
        }

        public override void Reset( bool pluginClosing ) {
            Dragging = null;
            WindowId = 0;
            DocumentId = 0;
            Managers.ForEach( x => x.Reset( pluginClosing ) );
            Managers.Clear();
            WindowSystem.RemoveAllWindows();
            LastFocusedManager = AddManager();
        }

        public override bool AnyWindowsOpen() => Managers.Any( x => x.IsOpen );

        public override void Show() {
            Managers.ForEach( x => x.Show() );
        }

        public override void Draw() => WindowSystem.Draw();

        public override void DrawCloseWindow( FileManagerBase manager ) {
            using var disable = ImRaii.Disabled( Managers.Count == 1 );
            if( ImGui.MenuItem( "Close Window" ) ) {
                if( Managers.Contains( manager ) ) RemoveManager( ( M )manager );
            }
        }

        public override unsafe bool DrawDragDrop( FileManagerBase _manager, IFileDocument? _document, string? targetDocumentName ) {
            // Allow nullable document to, for example, create a target in windows that have no documents
            if( ( _manager is M targetManager ) && ( _document is D || _document == null ) ) {
                var targetDocument = ( _document is D d ) ? d : null;

                if( targetDocument != null ) {
                    if( ImGui.BeginDragDropSource( ImGuiDragDropFlags.None ) ) {
                        ImGui.SetDragDropPayload( $"{Title}-DRAGDROP", null, 0 );
                        Dragging = (targetManager, targetDocument);
                        ImGui.Text( targetDocumentName ?? "..." );
                        ImGui.EndDragDropSource();
                    }
                }

                if( ImGui.BeginDragDropTarget() ) {
                    if( Dragging != null && ImGui.AcceptDragDropPayload( $"{Title}-DRAGDROP" ).Handle != null ) {
                        var sourceManager = Dragging!.Value.Item1;
                        var sourceDocument = Dragging!.Value.Item2;

                        if( sourceDocument != targetDocument ) {
                            if( sourceManager == targetManager && targetDocument != null ) { // Re-ordering
                                targetManager.MoveDocumentTo( sourceDocument, targetDocument );
                            }
                            else { // Moving it to another manager
                                sourceManager.RemoveDocument( sourceDocument, dispose: false );
                                if( targetDocument == null ) {
                                    targetManager.InsertDocument( sourceDocument );
                                }
                                else {
                                    targetManager.MoveDocumentTo( sourceDocument, targetDocument );
                                }
                            }
                        }

                        Dragging = null;
                        ImGui.EndDragDropTarget();
                        return true;
                    }
                    ImGui.EndDragDropTarget();
                }
            }
            return false;
        }

        private M ImportManager => LastFocusedManager ?? Managers[0];

        public override bool CanImport( string path ) => ImportManager.CanImport( path );

        public override void OpenSource( SelectResult result ) => ImportManager.OpenAsNewDocumentAndShow( result );

        public override void PenumbraImport( SelectResult selectedFile, SelectResult replacedFile ) => ImportManager.PenumbraImport( selectedFile, replacedFile );
    }
}