using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static VfxEditor.Formats.AvfxFormat.Base.Enums;

namespace VfxEditor.Formats.AvfxFormat.Curve.Lines {
    public static class LineEditorClipboard {
        private static readonly Dictionary<string, List<(KeyType, Vector4)>> Keys = [];
        private static bool IsColor = false;

        public static bool CanPaste( bool isColor ) => Keys.Count > 0 && IsColor == isColor;

        public static void Copy( IEnumerable<AvfxCurveData> curves, bool isColor ) {
            Keys.Clear();
            IsColor = isColor;
            foreach( var curve in curves ) Keys.Add( curve.GetAvfxName(), [.. curve.Keys.Select( x => x.CopyPasteData )] );
        }

        public static IEnumerable<(AvfxCurveData, List<(KeyType, Vector4)>)> GetMatches( List<AvfxCurveData> curves, bool isColor ) {
            if( !CanPaste( isColor ) ) yield break;
            if( Keys.Count == 1 && curves.Count == 1 ) {
                yield return (curves[0], Keys.First().Value);
                yield break;
            }

            foreach( var curve in curves ) {
                if( Keys.TryGetValue( curve.GetAvfxName(), out var keys ) ) yield return (curve, keys);
            }
        }
    }
}