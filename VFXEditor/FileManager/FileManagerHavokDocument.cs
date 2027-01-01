namespace VfxEditor.FileManager {
    public abstract class FileManagerHavokDocument<TFile> : FileManagerDocument<TFile> where TFile : FileManagerFile {
        protected string HkxTemp => WriteLocation.Replace( $".{Extension}", "_temp.hkx" );

        protected FileManagerHavokDocument( FileManagerWindowBase window, string writeLocation ) : base( window, writeLocation ) { }

        public override void Dispose() {
            base.Dispose();
            System.IO.File.Delete( HkxTemp );
        }
    }
}