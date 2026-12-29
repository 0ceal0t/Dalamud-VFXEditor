using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Data.Command;
using VfxEditor.Formats.AvfxFormat.Components.IntList;
using VfxEditor.Formats.AvfxFormat.Nodes.Select;
using VfxEditor.Utils;

namespace VfxEditor.Formats.AvfxFormat.Nodes.SelectList {
    public class AvfxNodeSelectList<T> : AvfxNodeSelectBase<T> where T : AvfxNode {
        private const int NONE = 255; // items are stored as bytes

        private readonly AvfxIntList Literal;
        private readonly int Limit;

        public AvfxNodeSelectList( AvfxNode node, string name, NodeGroup<T> group, AvfxIntList literal, int limit = 4, Func<string> ownerLabel = null ) : base( node, name, group, literal, ownerLabel ) {
            Literal = literal;
            Limit = limit;
            Setup();
        }

        protected override List<int> ReadLiteral() => [.. Literal.GetItems().Select( x => x == NONE ? -1 : x )];

        protected override void WriteLiteral( List<int> indexes ) => Literal.SetItems( [.. indexes.Select( x => x == -1 ? NONE : x )] );

        protected override void DrawBody( float inputWidth ) {
            for( var idx = 0; idx < Count; idx++ ) CopyPaste( $"{Name}_{idx}", idx );

            for( var idx = 0; idx < Count; idx++ ) {
                using var _ = ImRaii.PushId( idx );

                DrawCombo( idx, inputWidth );

                using var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing );
                DrawNavigate( idx );

                ImGui.SameLine();
                if( idx == 0 ) {
                    ImGui.Text( Name );
                }
                else {
                    // Remove button
                    using var font = ImRaii.PushFont( UiBuilder.IconFont );
                    if( UiUtils.RemoveButton( FontAwesomeIcon.Trash.ToIconString() ) ) {
                        var state = GetState();
                        state.RemoveAt( idx );
                        CommandManager.Add( new AvfxNodeSelectCommand<T>( this, state ) );
                        return;
                    }
                }
            }

            if( Count == 0 ) {
                ImGui.Text( Name );
                ImGui.TextColored( UiUtils.RED_COLOR, "WARNING: Add an item!" );
            }

            if( Group.Items.Count == 0 ) ImGui.TextColored( UiUtils.RED_COLOR, "WARNING: Add a selectable item first!" );

            if( Count < Limit ) {
                if( ImGui.SmallButton( $"+ {Name}" ) ) CommandManager.Add( new AvfxNodeSelectCommand<T>( this, [.. GetState(), null] ) );
                Literal.DrawUnassignPopup( Name );
            }
        }
    }
}