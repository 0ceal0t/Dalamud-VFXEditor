using Dalamud.Bindings.ImGui;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using VfxEditor.Data;
using VfxEditor.Data.Command;
using VfxEditor.Data.Copy;
using VfxEditor.FileManager.Interfaces;
using VfxEditor.Interop.Penumbra;
using VfxEditor.Select;
using VfxEditor.Ui.Export;
using VfxEditor.Utils;

namespace VfxEditor.FileManager {
    public abstract partial class FileManagerWindow<TDocument, TFile> : FileManagerWindowBase where TDocument : FileManagerDocument<TFile> where TFile : FileManagerFile {
        public TDocument ActiveDocument { get; protected set; }
        public TFile? ActiveFile => ActiveDocument?.File;

        public override string NewWriteLocation => Path.Combine( Plugin.Configuration.WriteLocation, $"{FormatName}Temp{Manager.NewDocumentId}.{Extension}" ).Replace( '\\', '/' );

        private readonly DocumentListWindow<TDocument, TFile> DocumentWindow;
        public readonly List<TDocument> Documents = [];

        private bool UseWindowColor = false;
        private Vector4 WindowColor = new( 1, 0, 0, 1 ); // TODO: pick a random one

        public FileManagerWindow( FileManagerBase manager ) : base( manager ) {
            DocumentWindow = new( Title, this );
            SourceSelect = CreateSelectDialog( $"{SelectDialogTitle} [LOADED]", true );
            ReplaceSelect = CreateSelectDialog( $"{SelectDialogTitle} [REPLACED]", false );
        }

        protected virtual string SelectDialogTitle => $"{FormatName} Select";

        // Called while the window is still being constructed
        protected abstract SelectDialog CreateSelectDialog( string title, bool isSource );

        // ===================

        public override bool SetSource( SelectResult result ) => ActiveDocument?.SetSource( result ) == true;

        public override void SetReplace( SelectResult result ) => ActiveDocument?.SetReplace( result );

        private void CheckKeybinds() {
            if( !ImGui.IsWindowFocused( ImGuiFocusedFlags.RootAndChildWindows ) ) return;
            if( Plugin.Configuration.CopyKeybind.KeyPressed() ) CopyManager.Copy();
            if( Plugin.Configuration.PasteKeybind.KeyPressed() ) CopyManager.Paste();
            if( Plugin.Configuration.UndoKeybind.KeyPressed() ) CommandManager.Undo();
            if( Plugin.Configuration.RedoKeybind.KeyPressed() ) CommandManager.Redo();
            ActiveDocument?.CheckKeybinds();
        }

        // ====================

        protected abstract TDocument GetNewDocument();

        public void AddDocument() {
            ActiveDocument = GetNewDocument();
            Documents.Add( ActiveDocument );
        }

        public void SelectDocument( TDocument document ) {
            ActiveDocument = document;
        }

        public void RemoveDocument( TDocument document, bool dispose = true ) {
            if( !Documents.Contains( document ) ) return;
            DocumentWindow.Reset();

            Documents.Remove( document );
            if( dispose ) { // Otherwise it's just being moved to another window, so keep its export selections
                document.Dispose();
                ExportDialog.RemoveDocument( document );
            }

            if( ActiveDocument == document ) ActiveDocument = Documents.Count > 0 ? Documents[0] : null;

            if( ActiveDocument == null ) {
                SourceSelect.Hide();
                ReplaceSelect.Hide();
            }

            PenumbraTempMod.MarkDirty();
        }

        public void MoveDocumentTo( TDocument document, TDocument targetDocument ) {
            if( document == targetDocument ) return;
            var targetIdx = Documents.IndexOf( targetDocument );
            if( targetIdx == -1 ) return;

            var sourceIdx = Documents.IndexOf( document );
            if( sourceIdx == -1 ) {
                document.SetWindow( this );
                Documents.Insert( targetIdx + 1, document );
                ActiveDocument = document;
                return;
            }

            Documents.RemoveAt( sourceIdx );
            Documents.Insert( targetIdx, document );
        }

        public void InsertDocument( TDocument document, int idx ) {
            if( Documents.Contains( document ) ) return;
            document.SetWindow( this );
            Documents.Insert( idx, document );
            ActiveDocument = document;
        }

        public void InsertDocument( TDocument document ) {
            if( Documents.Contains( document ) ) return;
            document.SetWindow( this );
            Documents.Add( document );
            ActiveDocument = document;
        }

        public IEnumerable<IFileDocument> GetDocuments() => Documents;

        public void WorkspaceImport( WorkspaceMetaDocument meta, string localPath ) {
            var newDocument = GetNewDocument();
            newDocument.LoadWorkspace( meta, localPath );
            ActiveDocument = newDocument;
            Documents.Add( newDocument );
        }

        public virtual void Reset( bool pluginClosing ) {
            Documents.ForEach( x => x.Dispose() );
            Documents.Clear();
            SourceSelect.Hide();
            ReplaceSelect.Hide();

            ActiveDocument = null;
            DocumentWindow.Reset();
        }

        public bool CanImport( string path ) => path.EndsWith( $".{Extension}", System.StringComparison.OrdinalIgnoreCase );

        // Loads a file without overwriting any of the documents which are already open
        private bool OpenAsNewDocument( SelectResult source ) {
            var previousDocument = ActiveDocument;
            var reuseDocument = previousDocument?.IsEmpty == true;
            if( !reuseDocument ) AddDocument();

            if( SetSource( source ) ) return true;

            // Couldn't be loaded, so don't leave an empty document behind
            if( !reuseDocument ) {
                RemoveDocument( ActiveDocument );
                ActiveDocument = previousDocument;
            }
            return false;
        }

        public void PenumbraImport( SelectResult selectedFile, SelectResult replacedFile ) {
            if( OpenAsNewDocument( selectedFile ) ) SetReplace( replacedFile );
        }

        public override void OpenAsNewDocumentAndShow( SelectResult result ) {
            if( OpenAsNewDocument( result ) ) Show();
        }

        public override WorkspaceWindow ToMeta() => base.ToMeta() with {
            UseWindowColor = UseWindowColor,
            WindowColor = WindowColor
        };

        public override void SetMeta( WorkspaceWindow? meta ) {
            base.SetMeta( meta );
            UseWindowColor = meta?.UseWindowColor ?? UseWindowColor;
            WindowColor = meta?.WindowColor ?? WindowColor;
        }
    }
}