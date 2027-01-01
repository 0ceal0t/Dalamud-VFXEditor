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
    public abstract class FileManager<TWindow, TDocument, TFile> : FileManagerBase where TWindow : FileManagerWindow<TDocument, TFile> where TDocument : FileManagerDocument<TFile> where TFile : FileManagerFile {
        public readonly List<TWindow> Windows = [];
        public List<TDocument> Documents => [.. Windows.SelectMany( x => x.Documents )];

        public TWindow LastFocusedWindow { get; protected set; } = null;

        private (TWindow, TDocument)? Dragging = null;

        public FileManager( string title, string formatName ) :
            this( title, formatName, formatName.ToLowerInvariant(), formatName, formatName ) { }

        public FileManager( string title, string formatName, string extension, string workspaceKey, string workspacePath ) :
            base( title, formatName, extension, workspaceKey, workspacePath ) {

            LastFocusedWindow = AddWindow();
        }

        protected abstract TWindow GetNewWindow();

        public TWindow AddWindow() {
            var newWindow = GetNewWindow();
            Windows.Add( newWindow );
            return newWindow;
        }

        public override void NewWindow() => AddWindow().Show();

        public override void ToNewWindow( FileManagerWindowBase currentWindow, IFileDocument document ) {
            if( ( currentWindow is TWindow w ) && ( document is TDocument d ) ) {
                w.RemoveDocument( d, dispose: false );
                var newWindow = AddWindow();
                newWindow.Show();
                newWindow.InsertDocument( d );
            }
        }

        public override void AddDefaultDocument() {
            Windows[0].AddDocument();
        }

        public void RemoveWindow( TWindow window ) {
            if( Windows.Count == 1 ) return; // can't remove the last window
            window.Reset( false );
            Windows.Remove( window );
            if( LastFocusedWindow == window ) LastFocusedWindow = Windows[0];
            WindowSystem.RemoveWindow( window );

            PenumbraTempMod.MarkDirty();
        }

        public override IEnumerable<IFileDocument> GetDocuments() => Windows.Select( x => x.GetDocuments() ).SelectMany( x => x );

        // ======================

        public override void WorkspaceImport( JObject meta, string loadLocation ) {
            var items = WorkspaceUtils.ReadFromMeta<WorkspaceMetaDocument>( meta, WorkspaceKey );
            if( items == null || items.Length == 0 ) return;

            var localPath = Path.Combine( loadLocation, WorkspacePath );
            foreach( var item in items ) {
                var windowIdx = item.WindowIndex ?? 0;
                while( windowIdx >= Windows.Count ) NewWindow();
                Windows[windowIdx].WorkspaceImport( item, localPath );
            }

            var windows = WorkspaceUtils.GetWindowData( meta, WorkspaceKey );
            while( ( windows?.Length - 1 ) >= Windows.Count ) NewWindow();

            foreach( var (window, idx) in Windows.WithIndex() ) {
                window.Show();
                // There can be more windows than were saved, if the workspace was added to one which was already open
                window.SetMeta( idx < windows?.Length ? windows[idx] : null );
            }
        }

        public override void WorkspaceExport( Dictionary<string, string> meta, string saveLocation, Dictionary<string, WorkspaceWindow[]> windows ) {
            var rootPath = Path.Combine( saveLocation, WorkspacePath );
            Directory.CreateDirectory( rootPath );

            List<WorkspaceMetaDocument> documentMeta = [];

            var idx = 0;
            foreach( var (window, windowIdx) in Windows.WithIndex() ) {
                foreach( var document in window.Documents ) {
                    document.WorkspaceExport( documentMeta, rootPath, $"{FormatName}Temp{idx}.{Extension}", windowIdx );
                    idx++;
                }
            }
            WorkspaceUtils.WriteToMeta( meta, documentMeta.ToArray(), WorkspaceKey );

            windows[WorkspaceKey] = [.. Windows.Select( x => x.ToMeta() )];
        }

        // ====================

        public override void SetLastFocusedWindow( FileManagerWindowBase window ) {
            if( window is TWindow w ) LastFocusedWindow = w;
        }

        public override void Reset( bool pluginClosing ) {
            Dragging = null;
            WindowId = 0;
            DocumentId = 0;
            Windows.ForEach( x => x.Reset( pluginClosing ) );
            Windows.Clear();
            WindowSystem.RemoveAllWindows();
            LastFocusedWindow = AddWindow();
        }

        public override bool AnyWindowsOpen() => Windows.Any( x => x.IsOpen );

        public override void Show() {
            Windows.ForEach( x => x.Show() );
        }

        public override void Draw() => WindowSystem.Draw();

        public override void DrawCloseWindow( FileManagerWindowBase window ) {
            using( var disabled = ImRaii.Disabled( Windows.Count == 1 ) ) {
                if( ImGui.MenuItem( "Close Window" ) ) {
                    if( Windows.Contains( window ) ) RemoveWindow( ( TWindow )window );
                }
            }
            UiUtils.Tooltip( "Close this window and all of its documents" );
        }

        public override unsafe bool DrawDragDrop( FileManagerWindowBase _window, IFileDocument? _document, string? targetDocumentName ) {
            // Allow nullable document to, for example, create a target in windows that have no documents
            if( ( _window is TWindow targetWindow ) && ( _document is TDocument || _document == null ) ) {
                var targetDocument = ( _document is TDocument d ) ? d : null;

                if( targetDocument != null ) {
                    if( ImGui.BeginDragDropSource( ImGuiDragDropFlags.None ) ) {
                        ImGui.SetDragDropPayload( $"{Title}-DRAGDROP", null, 0 );
                        Dragging = (targetWindow, targetDocument);
                        ImGui.Text( targetDocumentName ?? "..." );
                        ImGui.EndDragDropSource();
                    }
                }

                if( ImGui.BeginDragDropTarget() ) {
                    if( Dragging != null && ImGui.AcceptDragDropPayload( $"{Title}-DRAGDROP" ).Handle != null ) {
                        var sourceWindow = Dragging!.Value.Item1;
                        var sourceDocument = Dragging!.Value.Item2;

                        if( sourceDocument != targetDocument ) {
                            if( sourceWindow == targetWindow && targetDocument != null ) { // Re-ordering
                                targetWindow.MoveDocumentTo( sourceDocument, targetDocument );
                            }
                            else { // Moving it to another window
                                sourceWindow.RemoveDocument( sourceDocument, dispose: false );
                                if( targetDocument == null ) {
                                    targetWindow.InsertDocument( sourceDocument );
                                }
                                else {
                                    targetWindow.MoveDocumentTo( sourceDocument, targetDocument );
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

        private TWindow ImportWindow => LastFocusedWindow ?? Windows[0];

        public override bool CanImport( string path ) => ImportWindow.CanImport( path );

        public override void OpenSource( SelectResult result ) => ImportWindow.OpenAsNewDocumentAndShow( result );

        public override void PenumbraImport( SelectResult selectedFile, SelectResult replacedFile ) => ImportWindow.PenumbraImport( selectedFile, replacedFile );
    }
}