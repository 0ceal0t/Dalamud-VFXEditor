using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Numerics;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Components.Timeline {
    public abstract class TimelineRow {
        public bool IsExpanded = false;

        public abstract string Text { get; }

        protected virtual Vector4? TextColor => null;

        public virtual float Height => Math.Max( 25f, MathF.Ceiling( ImGui.GetTextLineHeight() ) + 7 );

        public virtual IReadOnlyList<TimelineRow> SubRows => [];

        public virtual bool? IsEnabled => null;

        public virtual void Toggle() { }

        public virtual bool CanRemove => false;

        public virtual bool CanAdd => false;

        public virtual void Remove() { }

        public virtual void OnAdd() { }

        // For popups opened in OnAdd
        public virtual void DrawAddPopup( TimelineCanvas canvas ) { }

        public virtual void OnDoubleClick() { }

        public virtual void DrawSelected() { }

        public abstract void DrawContent( TimelineContext ctx );

        public virtual void PostDrawText() { }

        public virtual void DrawLegend( TimelineContext ctx ) {
            var size = ctx.Height - 2;
            var pos = ctx.LegendMin + new Vector2( ctx.Indent > 0 ? 8 : 3, 1 ); // Leave some space after the arrow

            if( IsEnabled != null ) {
                var padding = MathF.Floor( Math.Max( size - ImGui.GetFontSize(), 0 ) / 2 );
                using var style = ImRaii.PushStyle( ImGuiStyleVar.FramePadding, new Vector2( padding ) );
                ImGui.SetCursorScreenPos( pos );
                var enabled = IsEnabled.Value;
                if( ImGui.Checkbox( "##Enabled", ref enabled ) ) Toggle();
                pos.X += size + 4;
            }

            ImGui.SetCursorScreenPos( pos with { Y = ctx.Min.Y } );
            DrawText( ctx );

            ImGui.TableNextColumn();
            if( CanAdd ) {
                ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 1 );
                if( DrawIconButton( FontAwesomeIcon.Plus, TimelineColors.Button, new Vector2( size ) ) ) ctx.Canvas.AddAfterDraw( this );
            }

            ImGui.TableNextColumn();
            if( CanRemove ) {
                ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 1 );
                if( DrawIconButton( FontAwesomeIcon.Trash, TimelineColors.Button, new Vector2( size ) ) ) ctx.Canvas.RemoveAfterDraw( this );
            }
        }

        private void DrawText( TimelineContext ctx ) {
            var textColor = ctx.Canvas.SelectedRow == this ? Plugin.Configuration.TimelineSelectedColor : TextColor;
            using var color = ImRaii.PushColor( ImGuiCol.Text, textColor == null ? TimelineColors.Text : ImGui.GetColorU32( textColor.Value ) );
            using var style = ImRaii.PushStyle( ImGuiStyleVar.SelectableTextAlign, new Vector2( 0, 0.5f ) );

            var text = TrimText( Text, ImGui.GetContentRegionAvail().X );
            var flags = ImGuiSelectableFlags.AllowDoubleClick | ImGuiSelectableFlags.SpanAllColumns | ImGuiSelectableFlags.AllowItemOverlap; // The buttons are on top
            var clicked = ImGui.Selectable( $"{text}###Text", ctx.Canvas.SelectedRow == this, flags, new Vector2( 0, ctx.Height ) );
            PostDrawText();

            if( !clicked ) return;

            ctx.Canvas.Select( this );
            if( ImGui.IsMouseDoubleClicked( ImGuiMouseButton.Left ) ) OnDoubleClick();
        }

        private static string TrimText( string text, float width ) {
            if( ImGui.CalcTextSize( text ).X <= width ) return text;
            var length = text.Length;
            while( length > 0 && ImGui.CalcTextSize( text[..length] + "..." ).X > width ) length--;
            return text[..length] + "...";
        }

        public static bool DrawIconButton( FontAwesomeIcon icon, uint color, Vector2 size ) {
            using var font = ImRaii.PushFont( UiBuilder.IconFont );
            using var style = ImRaii.PushStyle( ImGuiStyleVar.FramePadding, new Vector2( 0 ) );
            using var colors = ImRaii.PushColor( ImGuiCol.Text, color );
            colors.Push( ImGuiCol.Button, 0 );
            return ImGui.Button( icon.ToIconString(), size );
        }
    }
}