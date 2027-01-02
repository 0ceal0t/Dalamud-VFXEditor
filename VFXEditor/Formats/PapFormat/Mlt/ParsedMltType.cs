using VfxEditor.Parsing.Int;

namespace VfxEditor.Formats.PapFormat.Mlt {
    public class ParsedMltType : ParsedShort {
        public ParsedMltType( string name ) : base( name ) { }

        protected override void DrawBody() {
            if( Plugin.PapManager.MltFile is not { Rows.Count: > 0 } mltFile ) {
                base.DrawBody();
                return;
            }

            var type = Value;
            if( mltFile.Draw( ref type ) ) Update( type );
        }
    }
}