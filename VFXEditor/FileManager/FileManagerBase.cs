using Dalamud.Interface.Windowing;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using VfxEditor.Data.Copy;
using VfxEditor.FileManager.Interfaces;
using VfxEditor.Select;
using VfxEditor.Utils;

namespace VfxEditor.FileManager {
    public abstract class FileManagerBase : IFileManager {
        public readonly string FormatName;
        public readonly string Title;
        public readonly string Extension;
        public readonly string WorkspaceKey;
        public readonly string WorkspacePath;

        public readonly WindowSystem WindowSystem = new();

        public readonly CopyManager Copy = new(); // Shared, so that values can be copied between windows

        public int WindowId { get; protected set; } = 0;
        public int NewWindowId => WindowId++;

        protected int DocumentId = 0;
        public int NewDocumentId => DocumentId++;

        protected FileManagerBase( string title, string formatName, string extension, string workspaceKey, string workspacePath ) {
            Title = title;
            Extension = extension;
            WorkspaceKey = workspaceKey;
            WorkspacePath = workspacePath;
            FormatName = formatName;
        }

        public string GetId() => FormatName;

        public string GetName() => FormatName.ToLowerInvariant();

        public bool FileExists( string path ) => IFileManager.FileExist( this, path );

        public bool GetReplacePath( string path, out string replacePath ) => IFileManager.GetReplacePath( this, path, out replacePath );

        public abstract IEnumerable<IFileDocument> GetDocuments();

        public abstract void WorkspaceImport( JObject meta, string loadLocation );

        public abstract void WorkspaceExport( Dictionary<string, string> meta, string saveLocation, Dictionary<string, WorkspaceWindow[]> windows );

        public abstract void Show();

        public abstract void Reset( bool pluginClosing );

        public abstract bool AnyWindowsOpen();

        public abstract bool CanImport( string path );

        public abstract void PenumbraImport( SelectResult selectedFile, SelectResult replacedFile );

        public abstract void SetLastFocusedWindow( FileManagerWindowBase window );

        public abstract void AddDefaultDocument();

        public abstract void OpenSource( SelectResult result );

        public abstract void Draw();

        public abstract void NewWindow();

        public abstract void ToNewWindow( FileManagerWindowBase currentWindow, IFileDocument document );

        public abstract void DrawCloseWindow( FileManagerWindowBase window );

        public abstract bool DrawDragDrop( FileManagerWindowBase window, IFileDocument document, string documentName );
    }
}