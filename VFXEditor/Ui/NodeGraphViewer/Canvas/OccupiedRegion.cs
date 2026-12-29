using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Ui.NodeGraphViewer.Nodes;
using VfxEditor.Ui.NodeGraphViewer.Utils;

namespace VfxEditor.Ui.NodeGraphViewer.Canvas {
    public static class OccupiedRegion {
        private const float Padding = 8f;

        // Somewhere to put a new node. Uses the current positions, since nodes can be dragged or organized at any time
        public static Vector2 GetAvailablePosition( IEnumerable<Node> nodes, NodeMap map, Area area ) {
            var occupied = nodes
                .Select( x => (Start: map.GetNodeRelaPos( x ), Size: x.Style.GetSize()) )
                .Where( x => x.Start != null )
                .Select( x => (Start: x.Start.Value, End: x.Start.Value + x.Size) )
                .ToList();

            var position = new Vector2(
                GetLargestGap( occupied.Select( x => (x.Start.X, x.End.X) ), area.Start.X, area.End.X ),
                GetLargestGap( occupied.Select( x => (x.Start.Y, x.End.Y) ), area.Start.Y, area.End.Y )
            ) + new Vector2( Padding );

            // If there wasn't a gap, at least don't completely cover another node
            while( occupied.Any( x => Vector2.Distance( x.Start, position ) < Padding ) ) position += new Vector2( Padding * 3 );
            return position;
        }

        private static float GetLargestGap( IEnumerable<(float Start, float End)> occupied, float min, float max ) {
            var best = min;
            var bestSize = 0f;
            var current = min;
            foreach( var (start, end) in occupied.OrderBy( x => x.Start ) ) {
                CheckGap( start );
                current = Math.Max( current, end );
            }
            CheckGap( max );
            return best;

            void CheckGap( float gapEnd ) {
                var size = Math.Min( gapEnd, max ) - current;
                if( size <= bestSize ) return;
                best = current;
                bestSize = size;
            }
        }
    }
}