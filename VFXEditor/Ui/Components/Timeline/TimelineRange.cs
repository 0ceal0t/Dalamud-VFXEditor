using System;

namespace VfxEditor.Ui.Components.Timeline {
    public enum TimelineDragPart {
        Left,
        Right,
        Middle
    }

    public readonly record struct TimelineRange( int Start, int? Duration ) {
        public bool HasEnd => Duration != null;

        public int End => Start + Math.Max( Duration ?? 1, 1 );

        public TimelineRange Drag( TimelineDragPart part, int frames ) {
            if( frames == 0 ) return this;
            if( !HasEnd ) return part == TimelineDragPart.Right ? this : this with { Start = Math.Max( Start + frames, 0 ) };

            switch( part ) {
                case TimelineDragPart.Left:
                    var start = Math.Max( Math.Min( Start + frames, End - 1 ), 0 );
                    return new( start, Math.Max( End - start, 1 ) );
                case TimelineDragPart.Right:
                    return new( Start, Math.Max( End - Start + frames, 1 ) );
                default:
                    return new( Math.Max( Start + frames, 0 ), End - Start );
            }
        }
    }
}