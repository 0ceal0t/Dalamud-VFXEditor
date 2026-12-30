using System.IO;
using VfxEditor.FileManager;
using VfxEditor.Utils;

namespace VfxEditor.Formats.UldFormat {
    public class UldDocument : FileManagerMetaDocument<UldFile> {
        public override string Id => "Uld";
        public override string Extension => "uld";

        public UldDocument( UldManager manager, string writeLocation ) : base( manager, writeLocation ) { }

        public UldDocument( UldManager manager, string writeLocation, string localPath, WorkspaceMetaAdvanced data ) : base( manager, writeLocation, localPath, data ) { }

        protected override UldFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}