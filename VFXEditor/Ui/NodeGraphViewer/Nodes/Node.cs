using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Ui.NodeGraphViewer.Utils;
using VfxEditor.Utils;

namespace VfxEditor.Ui.NodeGraphViewer.Nodes {
    public abstract class Node {
        public static readonly Vector2 NodeInsidePadding = new( 10f, 3.5f );
        public static readonly Vector2 MinHandleSize = new( 50, 20 );
        public const float EdgeAnchorSize = 7.5f;
        public const float SlotSpacing = 25f;
        protected const float InteractDistance = 50f;

        private static int NODE_ID = 0;
        public readonly int Id = NODE_ID++;

        protected bool NeedReinit = false;
        public readonly NodeStyle Style = new( Vector2.Zero, Vector2.Zero );

        protected string Name;

        public virtual bool InputsOnRight => false;

        public Node() { }

        public string GetText() => Name;

        public virtual void SetHeader( string header, bool pAutoSizing = true, bool pAdjustWidthOnly = false, bool pChooseGreaterWidth = false ) {
            Name = header;
            Style.SetHandleTextSize( ImGui.CalcTextSize( Name ) );
            if( pAutoSizing ) AdjustSizeToHeader( pAdjustWidthOnly, pChooseGreaterWidth );
        }

        public virtual void AdjustSizeToHeader( bool pAdjustWidthOnly = false, bool pChooseGreaterWidth = false ) {
            if( pAdjustWidthOnly ) {
                var tW = ( ImGui.CalcTextSize( Name ) + NodeInsidePadding * 2 ).X;
                Style.SetSize( new( pChooseGreaterWidth ? ( tW > Style.GetSize().X ? tW : Style.GetSize().X ) : tW, Style.GetSize().Y ) );
            }
            else Style.SetSize( ImGui.CalcTextSize( Name ) + NodeInsidePadding * 2 );
        }

        protected virtual void DrawHandle( Vector2 pNodeOSP, float canvasScaling, ImDrawListPtr pDrawList, bool selected ) {
            var handleSize = Style.GetHandleSizeScaled( canvasScaling );
            NodeDrawing.DrawHandle( pDrawList, pNodeOSP, pNodeOSP + handleSize, Style, selected );

            ImGui.TextColored( ImGui.GetColorU32( ImGuiCol.Text ), Name );
        }

        public void DrawEdge(
            ImDrawListPtr drawList,
            Vector2 sourcePos,
            Vector2 targetPos,
            Slot source,
            Slot target,
            bool highlighted,
            bool highlightedNegative,
            ref (Slot, Slot) slotPopup
            ) {
            var anchorPosition = sourcePos + ( targetPos - sourcePos ) * 0.5f;
            var anchorHovered = source.HasPopup && DrawEdgeAnchor( anchorPosition, source, target, ref slotPopup );
            var color = ( highlightedNegative && !highlighted ) ? NodeUtils.Colors.NodeEdgeHighlight : NodeUtils.Colors.NodeEdge;
            var thickness = Plugin.Configuration.NodeGraphEdgeThickness;

            NodeDrawing.DrawEdge(
                drawList,
                sourcePos,
                targetPos,
                NodeDrawing.GetColor( color, highlighted || highlightedNegative ? ( highlightedNegative ? 0.55f : 1 ) : 0.5f ),
                ( highlighted || highlightedNegative ) ? thickness * 1.4f : thickness
            );

            if( !source.HasPopup ) return;
            drawList.AddCircleFilled( anchorPosition, EdgeAnchorSize * ( anchorHovered ? 0.6f : 0.4f ), ImGui.ColorConvertFloat4ToU32( NodeUtils.AdjustTransparency( color, anchorHovered ? 0.5f * 1.25f : 0.5f ) ) );
        }

        // Returns true if hovered
        private bool DrawEdgeAnchor( Vector2 anchorPosition, Slot source, Slot target, ref (Slot, Slot) slotPopup ) {
            var cursor = ImGui.GetCursorScreenPos();
            var anchorSize = new Vector2( EdgeAnchorSize, EdgeAnchorSize );
            var anchorHovered = false;

            ImGui.SetCursorScreenPos( anchorPosition - anchorSize );
            ImGui.InvisibleButton( $"anchor{Id}_{target.Node.Id}_{source.Index}_{target.Index}", anchorSize * 3f, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight | ImGuiButtonFlags.MouseButtonMiddle );

            if( ImGui.IsItemActive() ) {
                if( ImGui.GetIO().MouseClicked[0] == true ) {
                    slotPopup = (source, target);
                    ImGui.OpenPopup( "SlotPopup" );
                }
                else if( ImGui.GetIO().MouseClicked[1] == true ) CommandManager.Add( source.GetDisconnectCommand( target ) ); // remove with right-click
            }
            else {
                anchorHovered = ImGui.IsItemHovered();
            }

            ImGui.SetCursorScreenPos( cursor );
            return anchorHovered;
        }

        public abstract int GetOutputCount();
        public abstract List<Node> GetParents();

        public bool HasAncestor( Node node ) => HasAncestor( node, [] );

        private bool HasAncestor( Node node, HashSet<Node> visited ) {
            if( this == node ) return true;
            if( !visited.Add( this ) ) return false;
            return GetParents().Any( x => x.HasAncestor( node, visited ) );
        }
    }

    public abstract class Node<S> : Node where S : Slot {
        public readonly List<S> Inputs;
        public readonly List<S> Outputs;

        protected virtual Vector2 BodySize => new( 200, SlotSpacing * ( Inputs.Count + Outputs.Count ) + Style.GetHandleSize().Y );

        public Node() {
            Inputs = GetInputSlots();
            Outputs = GetOutputSlots();

            foreach( var (slot, idx) in Inputs.WithIndex() ) slot.Setup( this, idx, true );
            foreach( var (slot, idx) in Outputs.WithIndex() ) slot.Setup( this, idx, false );
        }

        public Node( string name ) : this() {
            Name = name;
            InitName();
        }

        protected void InitName() {
            if( Plugin.IsImguiSafe ) SetHeader( Name );
            else {
                Style.SetHandleTextSize( new Vector2( Name.Length * 6, 11 ) );
                Style.SetSize( new Vector2( Name.Length * 6, 11 ) + NodeInsidePadding * 2 );
                NeedReinit = true;
            }
            Style.SetSize( BodySize );
        }

        protected abstract List<S> GetInputSlots();
        protected abstract List<S> GetOutputSlots();
        // For nodes whose inputs can change. Only call this while drawing, since it needs to measure text
        protected void SetInputs( List<S> slots ) {
            Inputs.Clear();
            Inputs.AddRange( slots );
            foreach( var (slot, idx) in Inputs.WithIndex() ) slot.Setup( this, idx, true );
            Refresh();
        }

        public bool IsSlotPressed => Inputs.Any( x => x.Pressed ) || Outputs.Any( x => x.Pressed );

        public bool ChildOf( Node node ) => Inputs.Any( x => x.IsConnectedTo( node ) );

        public override List<Node> GetParents() => [.. Inputs.SelectMany( x => x.GetConnections().Select( x => x.Node ) )];
        public override int GetOutputCount() => Outputs.Count;

        protected virtual void Refresh() {
            SetHeader( Name );
            Style.SetSize( BodySize );
        }

        public void Draw( Vector2 nodePos, float canvasScaling, bool selected, float focusPercent, Slot connection, out Slot _connection ) {
            using var _ = ImRaii.PushId( Id );

            // Re-calculate ImGui-dependant members, if required.
            if( NeedReinit ) {
                Refresh();
                NeedReinit = false;
            }

            var nodeSize = Style.GetSizeScaled( canvasScaling );
            var endPosition = nodePos + nodeSize;
            var drawList = ImGui.GetWindowDrawList();
            var cursor = ImGui.GetCursorScreenPos();

            // Stops anything behind the node from being clicked. Windows are slow, so only add it when the mouse is close enough
            var interactPadding = new Vector2( InteractDistance );
            if( ImGui.IsMouseHoveringRect( nodePos - interactPadding, endPosition + interactPadding, false ) ) {
                ImGui.SetCursorScreenPos( nodePos );
                ImGui.BeginChild( $"{Id}", nodeSize, false, ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollbar );
                ImGui.EndChild();
            }

            NodeDrawing.DrawNode( drawList, nodePos, endPosition, canvasScaling, Style, selected );
            if( focusPercent >= 0f && focusPercent <= 1f ) NodeDrawing.DrawFocus( drawList, nodePos, endPosition, Style, focusPercent );

            NodeUtils.PushFontScale( canvasScaling );
            ImGui.PushClipRect( nodePos, endPosition, true );
            ImGui.SetCursorScreenPos( nodePos + NodeInsidePadding * canvasScaling );
            DrawHandle( nodePos, canvasScaling, drawList, selected );
            ImGui.PopClipRect();
            NodeUtils.PopFontScale();

            DrawBody( drawList, canvasScaling, nodePos, nodeSize );

            ImGui.SetCursorScreenPos( cursor );

            foreach( var slot in Inputs ) slot.Draw( drawList, slot.GetSlotPosition( nodePos, canvasScaling ), canvasScaling, selected, connection, out connection );
            foreach( var slot in Outputs ) slot.Draw( drawList, slot.GetSlotPosition( nodePos, canvasScaling ), canvasScaling, selected, connection, out connection );

            _connection = connection;
        }

        protected virtual void DrawBody( ImDrawListPtr drawList, float canvasScaling, Vector2 nodePos, Vector2 nodeSize ) { }
    }
}