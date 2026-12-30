using VfxEditor.FileManager.Interfaces;
using VfxEditor.Utils;

namespace VfxEditor.FileManager {
    public abstract class FileManagerMetaDocument<R> : FileManagerDocument<R, WorkspaceMetaAdvanced> where R : FileManagerFile, IWorkspaceItemFile {
        protected FileManagerMetaDocument( FileManagerBase manager, string writeLocation ) : base( manager, writeLocation ) { }

        protected FileManagerMetaDocument( FileManagerBase manager, string writeLocation, string localPath, WorkspaceMetaAdvanced data ) : this( manager, writeLocation ) {
            LoadWorkspace( localPath, data.RelativeLocation, data.Name, data.Source, data.Replace, data.Disabled );
            if( File != null ) new WorkspaceItemMeta( data.Renaming, data.Position ).ApplyTo( File.GetWorkspaceItems() );
        }

        public override WorkspaceMetaAdvanced GetWorkspaceMeta( string newPath, int windowIdx ) {
            var items = new WorkspaceItemMeta( File.GetWorkspaceItems() );
            return new() {
                Name = Name,
                RelativeLocation = newPath,
                Replace = Replace,
                Source = Source,
                Renaming = items.Renaming,
                Disabled = Disabled,
                WindowIndex = windowIdx,
                Position = items.Position
            };
        }
    }
}