using System;
using System.Collections.Generic;
using System.Numerics;

namespace VfxEditor.Tracker {
    public class TrackerOverlay {
        public Vector2 Position;
        public Vector2 Size;
        public readonly HashSet<TrackerItem> Items;

        public TrackerOverlay( Vector2 position, Vector2 size, HashSet<TrackerItem> items ) {
            Position = position;
            Size = size;
            Items = items;
        }

        private bool Overlaps( TrackerOverlay other ) =>
            Position.X < other.Position.X + other.Size.X && other.Position.X < Position.X + Size.X &&
            Position.Y < other.Position.Y + other.Size.Y && other.Position.Y < Position.Y + Size.Y;

        public static void Merge( List<TrackerOverlay> overlays, Func<Vector2, HashSet<TrackerItem>, Vector2> getSize ) {
            for( var i = 0; i < overlays.Count; i++ ) {
                var current = overlays[i];
                var j = 0;
                while( j < overlays.Count ) {
                    var other = overlays[j];
                    if( other == current || !current.Overlaps( other ) ) {
                        j++;
                        continue;
                    }

                    current.Items.UnionWith( other.Items );
                    current.Position = Vector2.Min( current.Position, other.Position );
                    current.Size = getSize( current.Position, current.Items );

                    overlays.RemoveAt( j );
                    if( j < i ) i--;
                    j = 0; // now larger, so check everything again
                }
            }
        }
    }
}