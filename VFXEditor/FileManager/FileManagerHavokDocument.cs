namespace VfxEditor.FileManager {
    public abstract class FileManagerHavokDocument<R> : FileManagerDocument<R> where R : FileManagerFile {
        protected string HkxTemp => WriteLocation.Replace( $".{Extension}", "_temp.hkx" );

        protected FileManagerHavokDocument( FileManagerBase manager, string writeLocation ) : base( manager, writeLocation ) { }

        public override void Dispose() {
            base.Dispose();
            System.IO.File.Delete( HkxTemp );
        }
    }
}