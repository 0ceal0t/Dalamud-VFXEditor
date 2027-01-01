using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Linq;
using VfxEditor.Data.Command;
using VfxEditor.Ui.Components.Base;
using VfxEditor.Utils;

namespace VfxEditor.Parsing.Int {
    public class ParsedIntSelect<T> : ParsedInt where T : class {
        private readonly Func<SelectView<T>> GetView;
        private readonly Func<T, int> ToValue;
        private readonly Func<T, int, string> GetText;
        private readonly int DefaultValue;

        public T Selected => ToValue == null ?
                ( ( Value < 0 || Value >= View.Items.Count ) ? null : View.Items[Value] ) :
                View.Items.FirstOrDefault( x => ToValue( x ) == Value, null );

        private SelectView<T> View => GetView();

        public ParsedIntSelect(
            string name, int defaultValue,
            Func<SelectView<T>> getView, Func<T, int> toValue, Func<T, int, string> getText,
            int size = 4 ) : base( name, size ) {

            GetView = getView;
            ToValue = toValue;
            GetText = getText;
            DefaultValue = defaultValue;
        }

        protected override void DrawBody() {
            var view = View;
            var selected = Selected; // can require a search through all the items

            ImGui.SetNextItemWidth( UiUtils.GetOffsetInputSize( FontAwesomeIcon.Share ) );
            using( var combo = ImRaii.Combo( $"##{Name}", selected == null ? $"[NONE]: {Value}" : GetText( selected, view.Items.IndexOf( selected ) ) ) ) {
                if( combo ) {
                    if( ImGui.Selectable( $"[NONE]: {DefaultValue}", selected == null ) ) CommandManager.Add( new ParsedSimpleCommand<int>( this, DefaultValue ) );
                    foreach( var (item, idx) in view.Items.WithIndex() ) {
                        using var _ = ImRaii.PushId( idx );
                        if( ImGui.Selectable( GetText( item, idx ), item == selected ) ) Update( ToValue == null ? idx : ToValue( item ) );
                    }
                }
            }

            // ================================================

            using var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing );
            ImGui.SameLine();
            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                using var dimmed = ImRaii.PushStyle( ImGuiStyleVar.Alpha, 0.5f, selected == null );
                if( ImGui.Button( FontAwesomeIcon.Share.ToIconString() ) ) {
                    view.SetSelected( selected );
                    UiUtils.ForceOpenTabs.Add( typeof( T ) );
                }
                UiUtils.Tooltip( "Navigate to selected item" );
            }

            ImGui.SameLine();
            ImGui.Text( Name );
        }
    }
}