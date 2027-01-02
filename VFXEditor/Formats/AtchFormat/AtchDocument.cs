using System.Collections.Generic;
using System.IO;
using VfxEditor.FileManager;
using VfxEditor.Interop.Penumbra.Meta;

namespace VfxEditor.Formats.AtchFormat {
    public class AtchDocument : FileManagerDocument<AtchFile> {
        public AtchDocument( AtchManagerWindow window, string writeLocation ) : base( window, writeLocation ) { }

        protected override AtchFile FileFromReader( BinaryReader reader, string sourcePath, bool verify ) => new( reader );

        protected override void RemoveReplace() {
            base.RemoveReplace();
            File?.ResetVanilla();
        }

        // Penumbra never loads .atch files from mods, edits have to be stored as ATCH meta manipulations instead
        public override bool HasFileReplacement => false;

        public override IEnumerable<MetaManipulation> GetManipulations() =>
            File == null || string.IsNullOrEmpty( ReplacePath ) ? [] : File.GetManipulations( ReplacePath );
    }
}