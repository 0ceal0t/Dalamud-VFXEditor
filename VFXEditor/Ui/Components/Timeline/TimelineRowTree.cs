using System;
using System.Collections.Generic;

namespace VfxEditor.Ui.Components.Timeline {
    public readonly record struct TimelineRowEntry<TRow>( TRow Row, int Depth, bool HasSubRows );

    public static class TimelineRowTree {
        public static List<TimelineRowEntry<TRow>> GetRows<TRow>( IReadOnlyList<TRow> rows, Func<TRow, IReadOnlyList<TRow>> getSubRows, Func<TRow, bool> isExpanded ) {
            var result = new List<TimelineRowEntry<TRow>>();
            AddRows( rows, 0 );
            return result;

            void AddRows( IReadOnlyList<TRow> current, int depth ) {
                foreach( var row in current ) {
                    var subRows = getSubRows( row );
                    result.Add( new( row, depth, subRows.Count > 0 ) );
                    if( isExpanded( row ) ) AddRows( subRows, depth + 1 );
                }
            }
        }
    }
}