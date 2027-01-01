using System;

namespace VfxEditor.Ui.Components.Timeline {
    public class TimelineViewport {
        private const float MinPixelsPerFrame = 0.1f;
        private const float MaxPixelsPerFrame = 50f;
        private const float Padding = 10f; // Space to the left of the first frame, so that dots there aren't cut off

        public float PixelsPerFrame { get; private set; } = 10f;
        public float FirstFrame { get; private set; } = 0f;
        public float Width { get; private set; } = 1f;
        public int MinFrame { get; private set; } = 0;
        public int MaxFrame { get; private set; } = 1;

        public float FrameCount => MaxFrame - MinFrame;
        private float FramesWidth => Math.Max( Width - Padding, 1f );
        public float VisibleFrames => FramesWidth / PixelsPerFrame;
        public float LastFrame => FirstFrame + VisibleFrames;

        public void Update( int minFrame, int maxFrame, float width ) {
            MinFrame = minFrame;
            MaxFrame = Math.Max( maxFrame, minFrame + 1 );
            Width = Math.Max( width, 1f );
            ScrollTo( FirstFrame );
        }

        public float FrameToPixel( float frame ) => Padding + ( frame - FirstFrame ) * PixelsPerFrame;

        public float PixelToFrame( float pixel ) => FirstFrame + ( pixel - Padding ) / PixelsPerFrame;

        public void ScrollTo( float frame ) {
            FirstFrame = Math.Clamp( frame, MinFrame, Math.Max( MaxFrame - VisibleFrames, MinFrame ) );
        }

        public void ShowFrames( float first, float last ) {
            var min = Math.Min( MinPixelsPerFrame, FramesWidth / FrameCount ); // can always zoom out enough to see everything
            PixelsPerFrame = Math.Clamp( FramesWidth / Math.Max( last - first, 0.01f ), min, MaxPixelsPerFrame );
            ScrollTo( first );
        }

        public int GetLabelStep( float minPixels ) {
            var step = 10;
            while( step * PixelsPerFrame < minPixels ) step *= 2;
            return step;
        }
    }
}