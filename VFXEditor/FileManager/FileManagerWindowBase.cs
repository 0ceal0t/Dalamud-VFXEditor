using Dalamud.Interface.Windowing;
using VfxEditor.Data;
using VfxEditor.Data.Copy;
using VfxEditor.FileManager.Interfaces;
using VfxEditor.Select;
using VfxEditor.Ui;

namespace VfxEditor.FileManager {
    public abstract class FileManagerWindowBase : DalamudWindow, ISelectDialogOwner {
        public readonly FileManagerBase Manager;
        public string FormatName => Manager.FormatName;
        public string Title => Manager.Title;
        public string Extension => Manager.Extension;

        public readonly int WindowId;

        public readonly ManagerConfiguration Configuration;

        public readonly CopyManager Copy = new();

        public readonly WindowSystem WindowSystem = new();

        public abstract string NewWriteLocation { get; }

        public SelectDialog SourceSelect { get; protected set; }
        public SelectDialog ReplaceSelect { get; protected set; }

        // The id (everything after "###") must match what FileManagerWindow.DrawBody() later assigns to
        // WindowName ($"...###{Title}-{WindowId}"), otherwise this window is born under one ImGui
        // id and permanently switches to a different one the first time it draws - two entirely
        // separate windows as far as ImGui/its ini persistence are concerned, so anything applied
        // to the constructor's id (including SetMeta()'s restored size/position) gets abandoned.
        protected FileManagerWindowBase( FileManagerBase manager ) :
            base( $"{manager.Title}###{manager.Title}-{manager.WindowId}", true, new( 800, 1000 ), manager.WindowSystem, isMainWindow: true ) {

            Manager = manager;
            WindowId = manager.NewWindowId;
            Configuration = Plugin.Configuration.GetManagerConfig( FormatName );
        }

        public ManagerConfiguration GetConfig() => Configuration;

        public void ShowSource() => SourceSelect.Show();

        public void ShowReplace() => ReplaceSelect.Show();

        public abstract bool SetSource( SelectResult result );

        public abstract void SetReplace( SelectResult result );

        public abstract void OpenAsNewDocumentAndShow( SelectResult result );

        public string GetId() => FormatName;

        public WindowSystem GetWindowSystem() => WindowSystem;

        public int GetWindowId() => WindowId;
    }
}