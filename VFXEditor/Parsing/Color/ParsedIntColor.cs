using Dalamud.Bindings.ImGui;
using System;
using System.IO;
using System.Numerics;

namespace VfxEditor.Parsing.Color {
    public class ParsedIntColor : ParsedSimpleBase<Vector4> {
        private bool Editing = false;
        private DateTime LastEditTime = DateTime.Now;
        private Vector4 StateBeforeEdit;

        public ParsedIntColor( string name, Vector4 value ) : base( name, value ) { }

        public ParsedIntColor( string name ) : base( name ) { }

        public override void Read( BinaryReader reader ) => Read( reader, 0 );

        public override void Read( BinaryReader reader, int size ) {
            Value.X = reader.ReadByte() / 255f;
            Value.Y = reader.ReadByte() / 255f;
            Value.Z = reader.ReadByte() / 255f;
            Value.W = reader.ReadByte() / 255f;
        }

        public override void Write( BinaryWriter writer ) {
            writer.Write( ToByte( Value.X ) );
            writer.Write( ToByte( Value.Y ) );
            writer.Write( ToByte( Value.Z ) );
            writer.Write( ToByte( Value.W ) );
        }

        private static byte ToByte( float value ) => ( byte )Math.Clamp( ( int )MathF.Round( value * 255f ), 0, 255 );

        protected override void DrawBody() {
            var prevValue = Value;
            if( InTable ) ImGui.SetCursorPosX( ImGui.GetCursorPosX() + ( ImGui.GetContentRegionAvail().X - ImGui.GetFrameHeight() ) / 2f );
            if( ImGui.ColorEdit4( Name, ref Value, ImGuiColorEditFlags.Float | ImGuiColorEditFlags.NoDragDrop | ( InTable ? ImGuiColorEditFlags.NoInputs : ImGuiColorEditFlags.None ) ) ) {
                if( !Editing ) {
                    Editing = true;
                    StateBeforeEdit = prevValue;
                }
                LastEditTime = DateTime.Now;
            }
            else if( Editing && ( DateTime.Now - LastEditTime ).TotalMilliseconds > 200 ) {
                Editing = false;
                Update( StateBeforeEdit, Value );
            }
        }
    }
}