using Dalamud.Bindings.ImGui;
using System.Globalization;

namespace VfxEditor.Parsing.Int {
    public class ParsedUIntHex : ParsedUInt {
        public ParsedUIntHex( string name ) : base( name ) { }

        public ParsedUIntHex( string name, uint value ) : base( name, value ) { }

        protected override void DrawBody() {
            var value = $"{Value:X8}";
            if( ImGui.InputText( Name, ref value, 256, ImGuiInputTextFlags.CharsHexadecimal ) ) {
                if( string.IsNullOrWhiteSpace( value ) ) Update( 0 );
                else if( uint.TryParse( value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var newValue ) ) Update( newValue );
            }
        }
    }
}