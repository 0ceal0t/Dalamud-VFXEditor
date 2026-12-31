using Dalamud.Interface.FontIdentifier;
using Dalamud.Interface.ManagedFontAtlas;
using System;
using System.Linq;

namespace VfxEditor.Ui.NodeGraphViewer.Utils {
    // Larger copy of the default font, so that text isn't blurry when zoomed in.
    // Only has Latin characters to keep the texture small, anything else needs to use the regular font
    public static class NodeFont {
        private const char FirstChar = ' ';
        private const char LastChar = '\u00FF';
        private static readonly ushort[] GlyphRanges = [FirstChar, LastChar, 0];

        private static IFontHandle Handle;

        public static IDisposable Push( float scale, string text ) {
            if( scale <= 1f || string.IsNullOrEmpty( text ) || text.Any( x => x < FirstChar || x > LastChar ) ) return null;

            Handle ??= Dalamud.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle( e => e.OnPreBuild( Build ) );
            return Handle.Available ? Handle.Push() : null;
        }

        private static void Build( IFontAtlasBuildToolkitPreBuild toolkit ) {
            const float scale = Canvas.NodeCanvas.MaxScale;
            var spec = Dalamud.PluginInterface.UiBuilder.DefaultFontSpec;

            toolkit.Font = spec is SingleFontSpec single ?
                ( single with {
                    SizePx = single.SizePx * scale,
                    GlyphOffset = single.GlyphOffset * scale,
                    LetterSpacing = single.LetterSpacing * scale,
                    GlyphRanges = GlyphRanges
                } ).AddToBuildToolkit( toolkit ) :
                toolkit.AddDalamudDefaultFont( spec.SizePx * scale, GlyphRanges );
        }

        public static void Dispose() {
            Handle?.Dispose();
            Handle = null;
        }
    }
}