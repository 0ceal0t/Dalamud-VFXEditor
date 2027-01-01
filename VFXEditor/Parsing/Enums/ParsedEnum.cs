using System;
using System.IO;
using System.Linq;
using VfxEditor.Utils;

namespace VfxEditor.Parsing.Enums {
    public class ParsedEnum<T> : ParsedSimpleBase<T> where T : Enum {
        private static readonly T[] Options = ( T[] )Enum.GetValues( typeof( T ) );

        private readonly int Size;

        public ParsedEnum( string name, T value, int size = 4 ) : base( name, value ) {
            Size = size;
        }

        public ParsedEnum( string name, int size = 4 ) : base( name ) {
            Size = size;
            Value = ( T )( object )0;
        }

        public override void Read( BinaryReader reader ) => Read( reader, 0 );

        public override void Read( BinaryReader reader, int size ) {
            var intValue = Size switch {
                4 => reader.ReadInt32(),
                2 => reader.ReadInt16(),
                1 => reader.ReadByte(),
                _ => reader.ReadByte()
            };
            Value = ( T )( object )intValue;
        }

        public override void Write( BinaryWriter writer ) {
            var intValue = Value == null ? -1 : ( int )( object )Value;
            if( Size == 4 ) writer.Write( intValue );
            else if( Size == 2 ) writer.Write( ( short )intValue );
            else writer.Write( ( byte )intValue );
        }

        protected override void DrawBody() {

            var text = Options.Contains( Value ) ? Value.ToString() : $"[UNKNOWN - {( int )( object )Value}]";
            if( UiUtils.EnumComboBox( Name, text, Options, Value, out var value ) ) Update( value );
        }
    }
}