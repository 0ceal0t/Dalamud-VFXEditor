using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Numerics;
using VfxEditor.Ui.Components.Base;
using VfxEditor.Utils;

namespace VfxEditor.Ui.Components.Dropdowns {
    public abstract class Dropdown<T> : SelectView<T> where T : class {
        protected virtual string Placeholder => "[NONE]";

        public Dropdown( string id, List<T> items ) : base( id, items ) { }

        public void Draw() {
            using var _ = ImRaii.PushId( Id );

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 3 );
            ClearSelectedIfRemoved();

            using( var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( 2, 4 ) ) ) {
                var leftRightSize = UiUtils.GetPaddedIconSize( FontAwesomeIcon.ChevronLeft ) - 5;
                var inputSize = UiUtils.GetOffsetInputSize( leftRightSize * 2 );

                DrawLeftRight();

                ImGui.SameLine();
                ImGui.SetNextItemWidth( inputSize );
                DrawCombo();
            }

            DrawControls();

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 3 );
            ImGui.Separator();
            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 3 );

            DrawBody();
        }

        protected virtual void DrawBody() {
            using var _ = ImRaii.PushId( Items.IndexOf( Selected ) );

            if( Selected != null ) DrawSelected();
            else ImGui.Text( "Select an item..." );
        }

        private void DrawLeftRight() {
            var index = Items.IndexOf( Selected ); // -1 if nothing is selected

            DrawArrow( FontAwesomeIcon.ChevronLeft, index - 1, index > 0 );
            ImGui.SameLine();
            DrawArrow( FontAwesomeIcon.ChevronRight, index + 1, index >= 0 && index < Items.Count - 1 );
        }

        private void DrawArrow( FontAwesomeIcon icon, int newIndex, bool enabled ) {
            using var font = ImRaii.PushFont( UiBuilder.IconFont );
            if( UiUtils.DisabledTransparentButton( icon.ToIconString(), new Vector4( 1 ), enabled ) ) Selected = Items[newIndex];
        }

        private void DrawCombo() {
            Vector4 col = new( 1 );
            var isColored = Selected != null && DoColor( Selected, out col );
            using var color = ImRaii.PushColor( ImGuiCol.Text, col, isColored );
            using var combo = ImRaii.Combo( "##Combo", Selected == null ? Placeholder : GetText( Selected, Items.IndexOf( Selected ) ) );
            if( !combo ) return;
            if( isColored ) color.Pop();

            for( var idx = 0; idx < Items.Count; idx++ ) DrawComboItem( Items[idx], idx );
        }

        private void DrawComboItem( T item, int idx ) {
            using var _ = ImRaii.PushId( idx );
            var isColored = DoColor( item, out var col );
            using var color = ImRaii.PushColor( ImGuiCol.Text, col, isColored );

            DrawSelectable( item, idx );
        }

        // Controls go on the same line as the combo
        protected override void DrawNewDeleteControls( Action onNew, Action<T> onDelete ) {
            using var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing );
            ImGui.SameLine();
            base.DrawNewDeleteControls( onNew, onDelete );
        }
    }
}