using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Ui.NodeGraphViewer.Utils;

namespace VfxEditor.Ui.NodeGraphViewer.Nodes {
    public abstract class Slot {
        private const float SlotRadius = 5f;

        public readonly string Name;

        public Node Node { get; protected set; }
        public int Index { get; protected set; }
        public bool IsInput { get; protected set; }

        public Slot( string name ) {
            Name = name;
        }

        public abstract List<Slot> GetConnections();
        public abstract ICommand GetConnectCommand( Slot target );
        public abstract ICommand GetDisconnectCommand( Slot target );
        public virtual bool CanConnect( Slot target ) => true;
        public virtual bool IsValid => true;
        public virtual string GetLabel() => Name;

        public void Setup( Node node, int index, bool isInput ) {
            Node = node;
            Index = index;
            IsInput = isInput;
        }

        public bool IsConnectedTo( Node node ) => GetConnections().Any( x => x.Node == node );

        public bool IsUnconnected() => GetConnections().Count == 0;

        public void Draw( ImDrawListPtr drawList, Vector2 position, float scaling, bool selected, Slot pending, out Slot _pending ) {
            var slotActive = pending == this;
            _pending = pending;
            using var _ = ImRaii.PushId( IsInput ? $"Input{Index}" : $"Output{Index}" );

            Vector2 size = new( SlotRadius, SlotRadius );
            var hovered = false;
            var cursor = ImGui.GetCursorScreenPos();
            ImGui.SetCursorScreenPos( position - ( size * 3f ) / 2f );
            if( ImGui.InvisibleButton( "##Button", size * 3f ) ) {
                if( pending.Node != Node && pending.IsInput != IsInput ) {
                    var (input, output) = IsInput ? (this, pending) : (pending, this);
                    if( input.CanConnect( output ) ) CommandManager.Add( input.GetConnectCommand( output ) );
                }

            }
            else if( ImGui.IsItemHovered() ) hovered = true;

            ImGui.SetCursorScreenPos( cursor );

            NodeUtils.PushFontScale( scaling );
            var textSize = ImGui.CalcTextSize( Name );
            drawList.AddText(
                position + new Vector2( IsInput ? 10f : ( -10f - textSize.X ), -textSize.Y / 2f ),
                IsUnconnected() && IsInput ? ImGui.GetColorU32( ImGuiCol.TextDisabled ) : ImGui.GetColorU32( ImGuiCol.Text ), Name );
            NodeUtils.PopFontScale();

            drawList.AddCircleFilled(
                position, size.X * ( ( hovered || slotActive ) ? 2f : 1 ),
                ImGui.ColorConvertFloat4ToU32( NodeUtils.AdjustTransparency(
                    NodeUtils.Colors.NodeFg,
                    ( selected || hovered || slotActive ) ? 1f : 0.7f ) ) );
            drawList.AddCircleFilled( position, ( size.X * 0.7f ) * ( ( hovered || slotActive ) ? 2.5f : 1 ), ImGui.ColorConvertFloat4ToU32( Node.Style.ColorBg ) );
            drawList.AddCircleFilled( position, ( size.X * 0.5f ) * ( ( hovered || slotActive ) ? 2.5f : 1 ), ImGui.ColorConvertFloat4ToU32( NodeUtils.AdjustTransparency( Node.Style.ColorUnique, ( selected || slotActive ) ? 0.55f : 0.25f ) ) );
        }

        public abstract void DrawPopup( Slot target );

        public Vector2 GetSlotPosition( Vector2 nodePosition, float scaling ) => nodePosition + new Vector2(
            IsInput ? 0 : Node.Style.GetHandleSizeScaled( scaling ).X,
            ( Node.SlotSpacing * ( IsInput ? Index + Node.GetOutputCount() : Index ) + Node.Style.GetHandleSize().Y + ( Node.SlotSpacing / 2f ) ) * scaling );
    }
}