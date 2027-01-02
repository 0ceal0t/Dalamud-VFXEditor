using System;
using System.Collections.Generic;
using System.IO;
using VfxEditor.FileManager.Interfaces;
using VfxEditor.Interop.Penumbra;
using VfxEditor.Interop.Penumbra.Meta;
using VfxEditor.Select;
using VfxEditor.Ui.Export;
using VfxEditor.Utils;

namespace VfxEditor.FileManager {
    public abstract partial class FileManagerDocument<TFile> : IFileDocument where TFile : FileManagerFile {
        public TFile File { get; protected set; }
        protected VerifiedStatus Verified => File == null ? VerifiedStatus.UNKNOWN : File.Verified;
        public bool Unsaved => File != null && File.Unsaved;
        public bool LocalSource => Source != null && Source.Type == SelectResultType.Local;
        public bool IsEmpty => File == null && Source == null && Replace == null;

        public string DisplayName => string.IsNullOrEmpty( Name ) ? ReplaceDisplay : Name;
        protected string Name = "";

        protected SelectResult Source;
        protected SelectResult Replace;
        public string SourceDisplay => Source == null ? "[NONE]" : Source.DisplayString;
        public string ReplaceDisplay => Replace == null ? "[NONE]" : Replace.DisplayString;
        public string ReplacePath => ( Disabled || Replace == null ) ? "" : Replace.Path;
        protected bool Disabled = false;

        private string SourceTextInput = "";
        private string ReplaceTextInput = "";

        public string WriteLocation { get; protected set; }

        public string Id => Window.FormatName;
        public string Extension => Window.Extension;

        protected FileManagerWindowBase Window { get; private set; }

        protected DateTime LastUpdate = DateTime.Now;

        public FileManagerDocument( FileManagerWindowBase window, string writeLocation ) {
            Window = window;
            WriteLocation = writeLocation;
        }

        // For when a document is moved to a different window
        public void SetWindow( FileManagerWindowBase window ) {
            Window = window;
        }

        public bool GetActiveReplacement( out string gamePath, out string localPath ) {
            gamePath = ReplacePath;
            localPath = WriteLocation;
            return File != null && !string.IsNullOrEmpty( gamePath ) && !string.IsNullOrEmpty( localPath );
        }

        protected virtual string PreviewPath => "";

        public bool GetPreviewReplacement( out string gamePath, out string localPath ) {
            gamePath = PreviewPath;
            localPath = WriteLocation;
            return File != null && !string.IsNullOrEmpty( gamePath ) && !string.IsNullOrEmpty( localPath );
        }

        public bool GetReplacePath( string path, out string replacePath ) {
            replacePath = null;
            if( File == null ) return false;

            replacePath = string.Equals( ReplacePath, path, StringComparison.OrdinalIgnoreCase ) ? WriteLocation : null;
            return !string.IsNullOrEmpty( replacePath );
        }

        protected abstract TFile FileFromReader( BinaryReader reader, string sourcePath, bool verify );

        private static void LoadError( string message ) {
            Dalamud.Error( message );
            Dalamud.ErrorNotification( message );
        }

        private bool Load( string path, string sourcePath, bool isLocal, bool verify ) {
            if( !( isLocal ? System.IO.File.Exists( path ) : Dalamud.DataManager.FileExists( path ) ) ) {
                LoadError( $"{( isLocal ? "Local" : "Game" )} file does not exist: {path}" );
                return false;
            }

            if( !path.EndsWith( $".{Extension}", StringComparison.OrdinalIgnoreCase ) ) {
                LoadError( $"Wrong file type, expected .{Extension}: {path}" );
                return false;
            }

            try {
                using Stream stream = isLocal ? System.IO.File.OpenRead( path ) : new MemoryStream( Dalamud.DataManager.GetFile( path ).Data );
                using var reader = new BinaryReader( stream );
                SwapFile( FileFromReader( reader, sourcePath, verify ) );
                return true;
            }
            catch( Exception e ) {
                Dalamud.Error( e, $"Error reading file: {path}" );
                Dalamud.ErrorNotification( $"Error reading file: {path}" );
                return false;
            }
        }

        private void SwapFile( TFile newFile ) {
            var oldFile = File;
            File = newFile;
            oldFile?.Dispose();
        }

        // =================

        // Returns false if the file couldn't be loaded, in which case the previous source and file are kept
        public bool SetSource( SelectResult result, bool addRecent = true ) {
            if( result == null ) return false;
            if( !Load( result.Path, result.Path, result.Type == SelectResultType.Local, true ) ) return false;

            Source = result;
            SourceTextInput = "";
            WriteFile( WriteLocation );
            PenumbraTempMod.MarkDirty();
            if( addRecent ) AddRecent( result );
            return true;
        }

        protected void RemoveSource() {
            File?.Dispose();
            File = null;
            Source = null;
            SourceTextInput = "";

            PenumbraTempMod.MarkDirty();
        }

        public void SetReplace( SelectResult result ) {
            Replace = result;
            ReplaceTextInput = "";

            PenumbraTempMod.MarkDirty();
            AddRecent( result );
        }

        private void AddRecent( SelectResult result ) => Plugin.Configuration.AddRecent( Window.Configuration.RecentItems, result );

        protected virtual void RemoveReplace() {
            Replace = null;
            ReplaceTextInput = "";

            PenumbraTempMod.MarkDirty();
        }

        // =====================

        protected void WriteFile( string path ) {
            if( File == null ) return;
            if( Plugin.Configuration?.LogDebug == true ) Dalamud.Log( $"Wrote {Id} file to {path}" );
            System.IO.File.WriteAllBytes( path, File.ToBytes() );
        }

        protected void ExportRawDialog() => UiUtils.WriteBytesDialog( $".{Extension}", File.ToBytes(), Extension, "ExportedFile" );

        public void Update() {
            if( ( DateTime.Now - LastUpdate ).TotalSeconds <= 0.2 ) return;
            LastUpdate = DateTime.Now;

            File?.Update();

            var newWriteLocation = Window.NewWriteLocation;
            WriteFile( newWriteLocation );
            WriteLocation = newWriteLocation;

            PenumbraTempMod.MarkDirty();
        }

        // =======================

        public virtual void LoadWorkspace( WorkspaceMetaDocument meta, string localPath ) {
            Name = meta.Name ?? "";
            Source = meta.Source;
            Replace = meta.Replace;
            Disabled = meta.Disabled;

            SourceTextInput = "";
            ReplaceTextInput = "";

            Load( WorkspaceUtils.ResolveWorkspacePath( meta.RelativeLocation, localPath ), Source?.Path, true, false );
            File?.Verified = VerifiedStatus.WORKSPACE;
            WriteFile( WriteLocation );
        }

        public string GetExportSource() => SourceDisplay;

        public string GetExportReplace() => DisplayName;

        public bool CanExport() => File != null && !string.IsNullOrEmpty( ReplacePath );

        public bool CanSaveToWorkspace() => File != null;

        public virtual bool HasFileReplacement => true;

        public virtual IEnumerable<MetaManipulation> GetManipulations() => [];

        public void PenumbraExport( string modFolder, string groupOption, Dictionary<string, string> filesOut ) {
            if( !HasFileReplacement ) return;
            var path = ReplacePath;
            if( string.IsNullOrEmpty( path ) || File == null ) return;
            var data = File.ToBytes();

            PenumbraUtils.WriteBytes( data, modFolder, groupOption, path, filesOut );
        }

        public void TextoolsExport( BinaryWriter writer, List<TTMPL_Simple> simplePartsOut, ref int modOffset ) {
            var path = ReplacePath;
            if( string.IsNullOrEmpty( path ) || File == null ) return;

            var modData = TexToolsUtils.CreateType2Data( File.ToBytes() );
            simplePartsOut.Add( TexToolsUtils.CreateModResource( path, modOffset, modData.Length ) );
            writer.Write( modData );
            modOffset += modData.Length;
        }

        protected virtual WorkspaceMetaDocument GetWorkspaceMeta( string newPath, int windowIdx ) => new() {
            Name = Name,
            RelativeLocation = newPath,
            Replace = Replace,
            Source = Source,
            Disabled = Disabled,
            WindowIndex = windowIdx
        };

        public void WorkspaceExport( List<WorkspaceMetaDocument> meta, string rootPath, string newPath, int windowIdx ) {
            if( !CanSaveToWorkspace() ) return;

            var newFullPath = Path.Combine( rootPath, newPath );
            System.IO.File.WriteAllBytes( newFullPath, File.ToBytes() );
            meta.Add( GetWorkspaceMeta( newPath, windowIdx ) );
        }

        public virtual void CheckKeybinds() {
            if( Plugin.Configuration.UpdateKeybind.KeyPressed() ) Update();
        }

        public virtual void Dispose() {
            File?.Dispose();
            File = null;
        }
    }
}