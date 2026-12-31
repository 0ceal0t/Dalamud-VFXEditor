using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Ui.NodeGraphViewer.Utils;

namespace VfxEditor.Ui.NodeGraphViewer.Nodes {
    public abstract class Slot {
        public const float SlotRadius = 5f;
        private const float InteractDistance = 50f;
        private const float MinLabelScale = 0.25f;
        private const float MinSlotScale = 1f; // So that slots are still visible and clickable when zoomed out
        private const float LabelPadding = 10f;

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

        public virtual Vector4 GetColor() => Node.Style.AccentColor;

        public void Draw( ImDrawListPtr drawList, Vector2 position, float scaling, Slot pending, out Slot _pending ) {
            var slotActive = pending == this;
            _pending = pending;

            var slotScaling = Math.Max( scaling, MinSlotScale );
            var size = new Vector2( SlotRadius * slotScaling );
            var hovered = false;
            if( Pressed || Vector2.Distance( ImGui.GetMousePos(), position ) < InteractDistance ) hovered = DrawButton( position, size, pending, ref _pending );

            if( scaling >= MinLabelScale ) DrawLabel( drawList, position, scaling, LabelPadding * slotScaling );

            NodeDrawing.DrawSlot( drawList, position, GetColor(), slotScaling, hovered || slotActive );
        }

        private void DrawLabel( ImDrawListPtr drawList, Vector2 position, float scaling, float padding ) {
            var label = GetLabel();
            NodeUtils.PushFontScale( scaling, label );
            var textSize = ImGui.CalcTextSize( label );
            drawList.AddText(
                position + new Vector2( OnRight ? ( -padding - textSize.X ) : padding, -textSize.Y / 2f ),
                IsInput && IsUnconnected() ? ImGui.GetColorU32( ImGuiCol.TextDisabled ) : ImGui.GetColorU32( ImGuiCol.Text ), label );
            NodeUtils.PopFontScale();
        }

        private bool DrawButton( Vector2 position, Vector2 size, Slot pending, ref Slot _pending ) {
            using var _ = ImRaii.PushId( IsInput ? $"Input{Index}" : $"Output{Index}" );

            var hovered = false;
            var cursor = ImGui.GetCursorScreenPos();
            ImGui.SetCursorScreenPos( position - ( size * 3f ) / 2f );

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
                if( IsInput && pending == null && ImGui.IsMouseClicked( ImGuiMouseButton.Right ) ) Disconnect();
            }
            ImGui.EndChild();

            ImGui.SetCursorScreenPos( cursor );
            return hovered;
        }

        private void Disconnect() {
            List<ICommand> commands = [.. GetConnections().Select( GetDisconnectCommand )];
            if( commands.Count > 0 ) CommandManager.Add( commands.Count == 1 ? commands[0] : new CompoundCommand( commands ) );
        }

        public virtual bool HasPopup => false;

        public virtual void DrawPopup( Slot target ) { }

        public Vector2 GetSlotPosition( Vector2 nodePosition, float scaling ) => nodePosition + new Vector2(
            OnRight ? Node.Style.GetHandleSizeScaled( scaling ).X : 0,
            ( Node.SlotSpacing * ( IsInput ? Index + Node.GetOutputCount() : Index ) + Node.Style.GetHandleSize().Y + ( Node.SlotSpacing / 2f ) ) * scaling );
    }
}