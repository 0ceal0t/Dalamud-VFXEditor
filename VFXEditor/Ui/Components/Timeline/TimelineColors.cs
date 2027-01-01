using Dalamud.Bindings.ImGui;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Components.Timeline {
    public static class TimelineColors {
        public static readonly uint Background = Rgb( 36, 36, 36 );
        public static readonly uint Header = Rgb( 55, 56, 61 );
        public static readonly uint HeaderLine = Rgb( 96, 96, 96 );
        public static readonly uint HeaderText = Rgb( 187, 187, 187 );

        public static readonly uint Row = Rgb( 61, 61, 65 );
        public static readonly uint RowAlternate = Rgb( 54, 54, 58 );
        public static readonly uint RowHovered = Rgb( 255, 255, 255, 24 );
        public static readonly uint GridLine = Rgb( 96, 96, 96, 48 );

        public static readonly uint Text = Rgb( 255, 255, 255 );
        public static readonly uint Arrow = Rgb( 187, 187, 187 );
        public static readonly uint Button = Rgb( 255, 255, 255 );

        public static readonly uint Outline = Rgb( 20, 20, 20 );
        public static readonly uint DotOutline = Rgb( 20, 20, 20 );
        public static readonly uint Highlight = Rgb( 255, 255, 255 );
        public static readonly uint Infinity = Rgb( 255, 255, 255 );

        public static readonly uint ScrollBar = Rgb( 16, 16, 16 );
        public static readonly uint ScrollThumb = Rgb( 80, 80, 80 );
        public static readonly uint ScrollThumbActive = Rgb( 96, 96, 96 );
        public static readonly uint ScrollHandle = Rgb( 102, 102, 102 );
        public static readonly uint ScrollHandleActive = Rgb( 170, 170, 170 );

        private static uint Rgb( int r, int g, int b, int a = 255 ) => ImGui.ColorConvertFloat4ToU32( UiUtils.RgbatoVec4( r, g, b, a ) );
    }
}