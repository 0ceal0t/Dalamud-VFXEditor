using VfxEditor.FileManager.Interfaces;
using VfxEditor.Utils;

namespace VfxEditor.FileManager {
    public abstract class FileManagerMetaDocument<TFile> : FileManagerDocument<TFile> where TFile : FileManagerFile, IWorkspaceItemFile {
        protected FileManagerMetaDocument( FileManagerWindowBase window, string writeLocation ) : base( window, writeLocation ) { }

        public override void LoadWorkspace( WorkspaceMetaDocument meta, string localPath ) {
            base.LoadWorkspace( meta, localPath );
            if( File != null ) new WorkspaceItemMeta( meta.Renaming, meta.Position ).ApplyTo( File.GetWorkspaceItems() );
        }

        protected override WorkspaceMetaDocument GetWorkspaceMeta( string newPath, int windowIdx ) {
            var items = new WorkspaceItemMeta( File.GetWorkspaceItems() );
            return base.GetWorkspaceMeta( newPath, windowIdx ) with {
                Renaming = items.Renaming,
                Position = items.Position
            };
        }
    }
}