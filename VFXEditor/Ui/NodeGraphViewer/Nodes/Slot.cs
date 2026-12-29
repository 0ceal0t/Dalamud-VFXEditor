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
        private const float InteractDistance = 50f;

        public readonly string Name;

        public Node Node { get; protected set; }
        public int Index { get; protected set; }
        public bool IsInput { get; protected set; }

        public bool Pressed { get; private set; } = false;

        private bool OnRight => IsInput == Node.InputsOnRight;

        public Slot( string name ) {
            Name = name;
        }

        public abstract List<Slot> GetConnections();
        public abstract ICommand GetConnectCommand( Slot target );
        public abstract ICommand GetDisconnectCommand( Slot target );
        public virtual bool CanConnect( Slot target ) => true;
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

            Vector2 size = new( SlotRadius, SlotRadius );
            // Every slot has its own window, and those are slow, so only add it when the mouse is close enough to use the slot (or is still holding it)
            var hovered = false;
            if( Pressed || Vector2.Distance( ImGui.GetMousePos(), position ) < InteractDistance ) hovered = DrawButton( position, size, pending, ref _pending );

            NodeUtils.PushFontScale( scaling );
            var label = GetLabel();
            var textSize = ImGui.CalcTextSize( label );
            drawList.AddText(
                position + new Vector2( OnRight ? ( -10f - textSize.X ) : 10f, -textSize.Y / 2f ),
                IsInput && IsUnconnected() ? ImGui.GetColorU32( ImGuiCol.TextDisabled ) : ImGui.GetColorU32( ImGuiCol.Text ), label );
            NodeUtils.PopFontScale();

            drawList.AddCircleFilled(
                position, size.X * ( ( hovered || slotActive ) ? 2f : 1 ),
                ImGui.ColorConvertFloat4ToU32( NodeUtils.AdjustTransparency(
                    NodeUtils.Colors.NodeFg,
                    ( selected || hovered || slotActive ) ? 1f : 0.7f ) ) );
            drawList.AddCircleFilled( position, ( size.X * 0.7f ) * ( ( hovered || slotActive ) ? 2.5f : 1 ), ImGui.ColorConvertFloat4ToU32( Node.Style.ColorBg ) );
            drawList.AddCircleFilled( position, ( size.X * 0.5f ) * ( ( hovered || slotActive ) ? 2.5f : 1 ), ImGui.ColorConvertFloat4ToU32( NodeUtils.AdjustTransparency( Node.Style.ColorUnique, ( selected || slotActive ) ? Node.Style.SlotOpacity.Selected : Node.Style.SlotOpacity.Normal ) ) );
        }

        // Returns true if hovered
        private bool DrawButton( Vector2 position, Vector2 size, Slot pending, ref Slot _pending ) {
            using var _ = ImRaii.PushId( IsInput ? $"Input{Index}" : $"Output{Index}" );

            var hovered = false;
            var cursor = ImGui.GetCursorScreenPos();
            ImGui.SetCursorScreenPos( position - ( size * 3f ) / 2f );
            // Needs its own window, otherwise the node's window blocks the half of the slot which overlaps it
            ImGui.BeginChild( "##Slot", size * 3f, false,
                ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse );
            var clicked = ImGui.InvisibleButton( "##Button", size * 3f );
            Pressed = ImGui.IsItemActive() || ImGui.IsItemDeactivated();
            if( clicked ) {
                if( pending == null ) _pending = this;
                else {
                    if( pending.Node != Node && pending.IsInput != IsInput ) {
                        var (input, output) = IsInput ? (this, pending) : (pending, this);
                        if( input.CanConnect( output ) ) CommandManager.Add( input.GetConnectCommand( output ) );
                    }
                    _pending = null;
                }
            }
            else if( ImGui.IsItemHovered() ) {
                hovered = true;
                // If there's a pending connection, right-clicking cancels it instead
                if( IsInput && pending == null && ImGui.IsMouseClicked( ImGuiMouseButton.Right ) ) Disconnect();
            }
            ImGui.EndChild();

            ImGui.SetCursorScreenPos( cursor );
            return hovered;
        }

        // Removes every connection, as a single undo step
        private void Disconnect() {
            List<ICommand> commands = [.. GetConnections().Select( GetDisconnectCommand )];
            if( commands.Count > 0 ) CommandManager.Add( commands.Count == 1 ? commands[0] : new CompoundCommand( commands ) );
        }

        // For inputs with data to edit on each connection. Adds a dot to the middle of the line, which opens the popup
        // when clicked, or disconnects when right-clicked. Otherwise, it's just a line, and right-clicking the input is the only way to disconnect it
        public virtual bool HasPopup => false;

        public virtual void DrawPopup( Slot target ) { }

        public Vector2 GetSlotPosition( Vector2 nodePosition, float scaling ) => nodePosition + new Vector2(
            OnRight ? Node.Style.GetHandleSizeScaled( scaling ).X : 0,
            ( Node.SlotSpacing * ( IsInput ? Index + Node.GetOutputCount() : Index ) + Node.Style.GetHandleSize().Y + ( Node.SlotSpacing / 2f ) ) * scaling );
    }
}