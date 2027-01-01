using System.IO;
using VfxEditor.FileManager;

namespace VfxEditor.Formats.SkpFormat {
    public class SkpDocument : FileManagerDocument<SkpFile> {
        public SkpDocument( SkpManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override SkpFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader, verify );
    }
}