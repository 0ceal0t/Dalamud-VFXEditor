using VfxEditor.Formats.TmbFormat.Utils;
using VfxEditor.Parsing;
using VfxEditor.Parsing.Int;

namespace VfxEditor.Formats.TmbFormat.Root {
    public class Tmdh : TmbItemWithId {
        public override string Magic => "TMDH";
        public override int Size => 0x10;
        public override int ExtraSize => 0;

        private readonly ParsedShort StartTime = new( "Start Time" );
        private readonly ParsedShort Length = new( "Length" );
        private readonly ParsedShort Unk3 = new( "Unknown 3" );

        public Tmdh( TmbFile file, TmbReader reader ) : base( file, reader ) {
            StartTime.Read( reader );
            Length.Read( reader );
            Unk3.Read( reader );
        }

        public override void Write( TmbWriter writer ) {
            base.Write( writer );
            StartTime.Write( writer );
            Length.Write( writer );
            Unk3.Write( writer );
        }

        public void Draw() {
            StartTime.Draw();
            Length.Draw();
            Unk3.Draw();
        }
    }
}