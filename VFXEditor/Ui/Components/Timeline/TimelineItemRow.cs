using System.Numerics;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Components.Timeline {
    public abstract class TimelineItemRow : TimelineRow {
        public abstract TimelineRange Range { get; set; }

        protected virtual Vector4? Color => null;

        protected static bool IsContentHovered( TimelineContext ctx, Vector2 min, Vector2 max ) =>
            ctx.IsHovered( ctx.ContentMin, ctx.Max ) && UiUtils.MouseOver( min, max );
    }
}