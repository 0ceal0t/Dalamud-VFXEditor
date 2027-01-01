using Dalamud.Bindings.ImGui;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using VfxEditor.Data;
using VfxEditor.FileBrowser;
using VfxEditor.FileManager.Interfaces;
using VfxEditor.Interop.Penumbra;
using VfxEditor.Select;
using VfxEditor.Ui.Export;
using VfxEditor.Ui.Import;
using VfxEditor.Utils;
using static VfxEditor.Ui.Import.PenumbraImportDialog;

namespace VfxEditor {
    public enum WorkspaceState {
        None,
        Loading,
        Cleanup
    }

    public partial class Plugin {
        public static string CurrentWorkspaceLocation { get; private set; } = "";
        public static string CurrentWorkspaceName => string.IsNullOrEmpty( CurrentWorkspaceLocation ) ? "" : Path.GetFileName( CurrentWorkspaceLocation );
        public static WorkspaceState State { get; private set; } = WorkspaceState.None;
        public static bool Saving { get; private set; } = false;

        private static readonly SemaphoreSlim SavingLock = new( 1, 1 );
        private static int BackupId = 0;

        private static int WorkspaceFileCount = 0;
        private static int LoadingCount = 0;
        private static DateTime LastAutoSave = DateTime.Now;

        // Return true if it's loading and the UI needs to be hidden
        private static bool CheckWorkspaceLoadState() {
            if( State == WorkspaceState.Cleanup ) {
                LastAutoSave = DateTime.Now;
                LoadingCount = 0;
                State = WorkspaceState.None;
                PenumbraTempMod.MarkDirty();
                return true;
            }

            if( State != WorkspaceState.None ) {
                DrawLoadingDialog();
                return true;
            }

            return false;
        }

        private static void CheckAutoSave() {
            if( !Configuration.AutosaveEnabled || Configuration.AutosaveSeconds < 10 ) return;
            if( ( DateTime.Now - LastAutoSave ).TotalSeconds <= Configuration.AutosaveSeconds ) return;

            LastAutoSave = DateTime.Now;

            // Try the next time
            if( Saving ) return;
            if( string.IsNullOrEmpty( CurrentWorkspaceLocation ) ) return;

            Dalamud.Log( "Autosaving workspace..." );
            if( Configuration.AutosaveBackups ) {
                ExportWorkspace( CurrentWorkspaceLocation.Replace( ".vfxworkspace", $" - {BackupId++ % Math.Max( 1, Configuration.BackupCount )}.vfxworkspace" ), false );
            }
            else ExportWorkspace(); // Overwrite current file
        }

        private static async void NewWorkspace() {
            State = WorkspaceState.Loading;
            WorkspaceFileCount = 0;
            try {
                await Task.Run( async () => {
                    await Task.Delay( 100 );

                    foreach( var manager in Managers.Where( x => x != null ) ) {
                        var isOpen = manager.AnyWindowsOpen();
                        manager.Reset( false );
                        manager.AddDefaultDocument();
                        if( isOpen ) manager.Show();
                    }

                    FileBrowserManager.Dispose();
                    ExportDialog.Reset();

                    CurrentWorkspaceLocation = "";
                } );
            }
            catch( Exception e ) {
                Dalamud.Error( e, "Error creating new workspace" );
                Dalamud.ErrorNotification( "Error creating new workspace" );
            }
            finally {
                State = WorkspaceState.Cleanup;
            }
        }

        private static void OpenWorkspacePenumbra( bool reset ) {
            PenumbraImportDialog.SetReset( reset );
            PenumbraImportDialog.SetCallback( CreateWorkspaceFromPenumbra );
            PenumbraImportDialog.Show();
        }

        private static async void CreateWorkspaceFromPenumbra( PenumbraImportResult res ) {
            State = WorkspaceState.Loading;
            var mod = res.Mod;

            WorkspaceFileCount = mod.SourceFiles.Where( x => res.Options.Contains( x.Key ) ).Sum( x => x.Value.Count );
            try {
                await Task.Run( () => {
                    if( res.Reset ) {
                        foreach( var manager in Managers.Where( x => x != null ) ) manager.Reset( false );
                        CurrentWorkspaceLocation = ""; // Otherwise, saving would overwrite the previous workspace with the mod
                    }
                    foreach( var option in mod.SourceFiles ) {
                        var optionName = option.Key;
                        if( !res.Options.Contains( optionName ) ) continue;

                        foreach( var file in option.Value ) {
                            var gamePath = "";
                            var filePath = "";
                            if( file.Contains( '|' ) ) {
                                var split = file.Split( "|" );
                                gamePath = split[0];
                                filePath = split[1];
                            }
                            var selectedFile = new SelectResult( SelectResultType.Local, gamePath, $"[PEN] {optionName} : {gamePath}", filePath );
                            var replacedFile = new SelectResult( SelectResultType.Local, gamePath, $"{gamePath}", gamePath );
                            foreach( var manager in Managers.Where( x => x != null ) ) {
                                if( manager.CanImport( gamePath ) ) {
                                    manager.PenumbraImport( selectedFile, replacedFile );
                                    Dalamud.Log( "Imported " + selectedFile.Path );
                                }
                            }
                        }
                    }
                } );
            }
            catch( Exception e ) {
                Dalamud.Error( e, "Error importing Penumbra mod" );
                Dalamud.ErrorNotification( "Error importing Penumbra mod" );
            }
            finally {
                State = WorkspaceState.Cleanup;
            }
        }

        private static void OpenWorkspace( bool reset ) {
            FileBrowserManager.OpenFileDialog( "Select a Workspace File", "Workspace{.vfxworkspace,.json},.*", ( ok, res ) => {
                if( !ok ) return;
                try {
                    var extension = new FileInfo( res ).Extension;
                    if( extension == ".json" ) { // OLD
                        var directory = Path.GetDirectoryName( res );
                        OpenWorkspaceAsync( directory.TrimEnd( Path.DirectorySeparatorChar ) + ".vfxworkspace", Path.GetDirectoryName( res ), false, reset ); // Move to new format
                    }
                    else if( extension == ".vfxworkspace" ) { // NEW
                        OpenWorkspaceAsync( res, reset );
                    }
                }
                catch( Exception e ) {
                    Dalamud.Error( e, "Could not load workspace" );
                }
            } );
        }

        private static void OpenWorkspaceAsync( string loadLocation, bool reset ) => OpenWorkspaceAsync( loadLocation, Path.Combine( Path.GetDirectoryName( loadLocation ), "VFX_WORKSPACE_IN" ), true, reset );

        private static void OpenWorkspaceAsync( string loadLocation, string tempDir, bool unzip, bool reset ) {
            State = WorkspaceState.Loading;
            Task.Run( async () => {
                try {
                    await Task.Delay( 100 );
                    if( unzip ) ZipFile.ExtractToDirectory( loadLocation, tempDir, true );

                    if( OpenWorkspaceFolder( tempDir, reset ) ) {
                        if( reset ) { // When appending, keep saving to the original workspace
                            CurrentWorkspaceLocation = loadLocation;
                            BackupId = 0;
                        }
                        if( reset || unzip ) Configuration.AddRecentWorkspace( loadLocation );
                    }
                }
                catch( Exception e ) {
                    Dalamud.Error( e, $"Error loading workspace: {loadLocation}" );
                    Dalamud.ErrorNotification( "Error loading workspace" );
                }
                finally {
                    try {
                        if( unzip && Directory.Exists( tempDir ) ) Directory.Delete( tempDir, true );
                    }
                    catch( Exception e ) {
                        Dalamud.Error( e, $"Could not delete {tempDir}" );
                    }
                    // Cleanup re-syncs Penumbra, which is also needed if a reset happened before a failure
                    State = WorkspaceState.Cleanup;
                }
            } );
        }

        private static bool OpenWorkspaceFolder( string loadLocation, bool reset ) {
            WorkspaceFileCount = Directory.GetFiles( loadLocation, "*.*", SearchOption.AllDirectories ).Length;
            Dalamud.Log( $"Loading {WorkspaceFileCount} files from {loadLocation}" );

            var metaPath = Path.Combine( loadLocation, "vfx_workspace.json" );
            if( !File.Exists( metaPath ) ) {
                Dalamud.Error( "vfx_workspace.json does not exist" );
                return false;
            }

            var existingDocuments = new Dictionary<IFileManager, HashSet<IFileDocument>>(); // Before import
            var meta = JObject.Parse( File.ReadAllText( metaPath ) );
            foreach( var manager in Managers.Where( x => x != null ) ) {
                if( reset ) manager.Reset( false );
                existingDocuments[manager] = [.. manager.GetDocuments()];
                manager.WorkspaceImport( meta, loadLocation );
            }

            if( reset ) ExportDialog.Reset();
            PenumbraExportDialog.WorkspaceImport( meta, existingDocuments );

            FileBrowserManager.Dispose();

            return true;
        }

        private static void DrawLoadingDialog() {
            if( ImGui.Begin( UiUtils.WindowId( "Loading Workspace..." ), ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoDocking ) ) {
                // Documents are being added on another thread, so the lists can change while counting
                try {
                    LoadingCount = WorkspaceFileCount == 0 ? 0 : Managers.Where( x => x != null ).Select( x => x.GetDocuments().Count() ).Sum();
                }
                catch( InvalidOperationException ) { }

                var count = LoadingCount;
                ImGui.Text( $"{count} / {WorkspaceFileCount}" );

                var pos = ImGui.GetCursorScreenPos();
                var width = 300f;
                var height = 20f;
                ImGui.Dummy( new( width, height ) );

                var filled = Math.Min( width, WorkspaceFileCount == 0 ? 0 : ( ( float )count / WorkspaceFileCount ) * width );

                var drawList = ImGui.GetWindowDrawList();
                drawList.AddRectFilled( pos, pos + new Vector2( width, height ), ImGui.GetColorU32( ImGuiCol.FrameBg ), 5f );
                if( count > 0 ) {
                    drawList.AddRectFilled( pos, pos + new Vector2( filled, height ), ImGui.ColorConvertFloat4ToU32( UiUtils.PARSED_GREEN ), 5f );
                }
            }
            ImGui.End();
        }

        // =================================

        private static void SaveWorkspace() {
            if( string.IsNullOrEmpty( CurrentWorkspaceLocation ) ) SaveAsWorkspace();
            else ExportWorkspace();
        }

        private static void SaveAsWorkspace() {
            FileBrowserManager.SaveFileDialog( "Select a Save Location", ".vfxworkspace", "workspace", "vfxworkspace", ( ok, res ) => {
                if( !ok ) return;
                ExportWorkspace( res );
                Configuration.AddRecentWorkspace( res );
            } );
        }

        private static void ExportWorkspace( string location = null, bool updateLocation = true ) {
            Task.Run( async () => {
                if( !await SavingLock.WaitAsync( 1000 ) ) {
                    Dalamud.Error( "Could not get lock" );
                    return;
                }
                Saving = true;

                try {
                    var workspaceLocation = string.IsNullOrEmpty( location ) ? CurrentWorkspaceLocation : location;

                    var saveLocation = Path.Combine( Path.GetDirectoryName( workspaceLocation ), "VFX_WORKSPACE_OUT" );
                    if( Directory.Exists( saveLocation ) ) Directory.Delete( saveLocation, true ); // left over from a failed save
                    Directory.CreateDirectory( saveLocation );

                    var meta = new Dictionary<string, string>();
                    var windows = new Dictionary<string, WorkspaceWindow[]>();
                    Managers.ForEach( x => x?.WorkspaceExport( meta, saveLocation, windows ) );
                    meta["windows"] = JsonConvert.SerializeObject( new WorkspaceWindowMeta() {
                        Windows = windows
                    } );

                    PenumbraExportDialog.WorkspaceExport( meta );

                    var metaPath = Path.Combine( saveLocation, "vfx_workspace.json" );
                    var metaString = JsonConvert.SerializeObject( meta );
                    File.WriteAllText( metaPath, metaString );

                    WorkspaceUtils.WriteZip( saveLocation, workspaceLocation );
                    Dalamud.Log( $"Saved to {workspaceLocation}" );
                    Directory.Delete( saveLocation, true );

                    if( updateLocation ) {
                        CurrentWorkspaceLocation = workspaceLocation;
                        BackupId = 0;
                    }
                }
                catch( Exception ex ) {
                    Dalamud.Error( ex, "Error saving workspace" );
                }

                SavingLock.Release(); // Make sure to release!
                Saving = false;
            } );
        }
    }
}