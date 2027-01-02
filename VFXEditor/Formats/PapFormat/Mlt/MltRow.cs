using Lumina.Data;
using System;
using System.Collections.Generic;
using System.Text;
using VfxEditor.Parsing.Flag;

namespace VfxEditor.Formats.PapFormat.Mlt {
    [Flags]
    public enum MltRowFlags : int {
        Second_Skeleton = 0x01,
        Unknown_1 = 0x02,
        Full_Weight = 0x04,
        Face = 0x08,
        Material = 0x10,
        Skip_Layer_Sharing = 0x20,
        Unknown_6 = 0x40,
        Blocks_Blink = 0x80,
        Blocks_Lips = 0x100,
        Lips = 0x200,
        Blink = 0x400,
        No_Fade_In = 0x800,
        Unknown_12 = 0x1000,
        Unknown_13 = 0x2000
    }

    public class MltRow {
        public readonly int Type;
        public readonly int LineId;
        public readonly int Priority;
        public readonly ParsedFlag<MltRowFlags> Flags = new( "Flags" );
        public readonly List<MltRowFlags> SetFlags = [];
        public readonly List<string> Patterns = [];
        public readonly List<int> Layers = [];

        public MltRow( int type, LuminaBinaryReader reader ) {
            Type = type;
            var layerMask = reader.ReadUInt64();
            for( var i = 0; i < 64; i++ ) {
                if( ( layerMask & ( 1UL << i ) ) != 0 ) Layers.Add( i );
            }

            Flags.Read( reader );
            foreach( var flag in Enum.GetValues<MltRowFlags>() ) {
                if( Flags.HasFlag( flag ) ) SetFlags.Add( flag );
            }

            Priority = reader.ReadUInt16();
            LineId = reader.ReadByte();
            reader.ReadSByte(); // unknown

            var numPatterns = reader.ReadByte();
            for( var i = 0; i < numPatterns; i++ ) {
                Patterns.Add( Encoding.ASCII.GetString( reader.ReadBytes( 16 ) ).TrimEnd( '\0' ) );
            }
        }

        public string GetText() => $"{Type}: " + string.Join( ", ", Patterns );
    }
}