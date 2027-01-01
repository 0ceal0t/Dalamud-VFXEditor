using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Numerics;
using VfxEditor.Ui.Components.Base;

namespace VfxEditor.Ui.Components.SplitViews {
    public abstract class SplitView<T> : SelectView<T> where T : class {
        private readonly int InitialWidth;
        private bool DrawOnce = false;

        public SplitView( string id, List<T> items, int initialWidth = 200 ) : base( id, items ) {
            InitialWidth = initialWidth;
        }

        public virtual void Draw() {
            using var _ = ImRaii.PushId( Id );

            using( var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( 0, 4 ) ) ) {
                ImGui.Columns( 2, "Columns", true );

                using( var spacing = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing ) ) {
                    DrawControls();
                }

                using var left = ImRaii.Child( "Left" );
                style.Pop();

                DrawLeftColumn();
            }

            if( !DrawOnce ) {
                ImGui.SetColumnWidth( 0, InitialWidth );
                DrawOnce = true;
            }
            ImGui.NextColumn();

            using( var right = ImRaii.Child( "Right" ) ) {
                if( Selected == null ) ImGui.TextDisabled( "Select an item..." );
                else DrawSelected();
            }

            ImGui.Columns( 1 );
        }

        protected virtual void DrawLeftColumn() {
            ClearSelectedIfRemoved();

            for( var idx = 0; idx < Items.Count; idx++ ) {
                var item = Items[idx];

                using var _ = ImRaii.PushId( idx );
                var isColored = DoColor( item, out var col );
                using var color = ImRaii.PushColor( ImGuiCol.Text, col, isColored );

                if( DrawLeftItem( item, idx ) ) break; // break if list modified
            }
        }

        // Returns true if the list was modified
        protected virtual bool DrawLeftItem( T item, int idx ) {
            DrawSelectable( item, idx );
            return false;
        }
    }
}