using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace VfxEditor.Interop.Penumbra.Meta {
    public static class PenumbraMetaWriter {
        private const byte JsonVersion = 0; // Same JSON as in mod files. Other versions are binary

        // If multiple manipulations target the same thing, the first one wins
        public static JArray ToJson( IEnumerable<MetaManipulation> manipulations ) =>
            [.. manipulations.DistinctBy( x => x.Key ).Select( x => x.ToJson() )];

        // For temporary mods
        public static string ToBase64( IEnumerable<MetaManipulation> manipulations ) {
            var json = ToJson( manipulations );
            if( json.Count == 0 ) return string.Empty;

            using var output = new MemoryStream();
            using( var zip = new GZipStream( output, CompressionMode.Compress, true ) ) {
                zip.WriteByte( JsonVersion );
                zip.Write( Encoding.UTF8.GetBytes( json.ToString( Formatting.None ) ) );
            }
            return Convert.ToBase64String( output.ToArray() );
        }
    }
}