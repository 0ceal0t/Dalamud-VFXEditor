using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace VfxEditor.Ui.NodeGraphViewer.Utils {
    [Flags]
    public enum CanvasDrawFlags {
        None = 0,
        NoInteract = 1,
        NoCanvasInteraction = 2,
        NoNodeInteraction = 4,
        NoNodeDrag = 8,
        NoNodeSnap = 16,
        StateNodeDrag = 32,
        StateCanvasDrag = 64,
        NoCanvasDrag = 128,
        NoCanvasZooming = 256
    }

    public class NodeUtils {
        private static readonly Stack<float> FontScaleStack = new();

        public static void PushFontScale( float scale ) {
            var newScale = ImGui.GetFont().Scale * scale;
            FontScaleStack.Push( newScale );
            ImGui.SetWindowFontScale( newScale );
        }

        public static void PopFontScale() {
            FontScaleStack.Pop();
            ImGui.SetWindowFontScale( FontScaleStack.Count == 0 ? 1f : FontScaleStack.Peek() );
        }

        // https://stackoverflow.com/questions/5953552/how-to-get-the-closest-number-from-a-listint-with-linq
        public static float? GetClosestItem( float itemToCompare, List<float> items )
            => items.Count == 0
               ? null
               : items.Aggregate( ( x, y ) => Math.Abs( x - itemToCompare ) < Math.Abs( y - itemToCompare ) ? x : y );
        public static void AlignRight( float pTargetItemWidth, bool pConsiderScrollbar = false, bool pConsiderImguiPaddings = true ) {
            var tStyle = ImGui.GetStyle();
            var tPadding = ( pConsiderImguiPaddings ? tStyle.WindowPadding.X + tStyle.FramePadding.X : 0 )
                             + ( pConsiderScrollbar ? tStyle.ScrollbarSize : 0 );
            ImGui.SetCursorPosX( ImGui.GetWindowWidth() - pTargetItemWidth - tPadding );
        }

        public static bool IsLineIntersectRect( Vector2 a, Vector2 b, Area area ) {
            if( Math.Min( a.X, b.X ) > area.End.X ) return false;
            if( Math.Max( a.X, b.X ) < area.Start.X ) return false;
            if( Math.Min( a.Y, b.Y ) > area.End.Y ) return false;
            if( Math.Max( a.Y, b.Y ) < area.Start.Y ) return false;
            if( area.CheckPosIsWithin( a ) ) return true;
            if( area.CheckPosIsWithin( a ) ) return true;
            return true;
        }

        public static Vector4 AdjustTransparency( Vector4 pColor, float pTransparency ) => new( pColor.X, pColor.Y, pColor.Z, pTransparency );

        internal class Colors {
            public static readonly Vector4 AccentColor = new( 0.61f, 0.79f, 0.92f, 0.4f );
            public static Vector4 NodeBg => Plugin.Configuration.NodeGraphNodeColor;
            public static Vector4 NodeFg => Plugin.Configuration.NodeGraphOutlineColor;
            public static Vector4 Grid => Plugin.Configuration.NodeGraphGridColor;
            public static Vector4 NodeEdge => Plugin.Configuration.NodeGraphEdgeColor;
            public static Vector4 NodeEdgeHighlight => Plugin.Configuration.NodeGraphNodeEdgeHighlight;
            public static Vector4 SnapLine => Plugin.Configuration.NodeGraphSnapline;
        }
    }
}