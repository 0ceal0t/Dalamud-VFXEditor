using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Ui.NodeGraphViewer.Commands;
using VfxEditor.Ui.NodeGraphViewer.Nodes;
using VfxEditor.Ui.NodeGraphViewer.Utils;

namespace VfxEditor.Ui.NodeGraphViewer.Canvas {
    public class NodeCanvas {
        public const float MinScale = 0.1f;
        public const float MaxScale = 2f;
        public const float StepScale = 0.1f;
    }

    public class NodeCanvas<T, S> where T : Node<S> where S : Slot {
        public readonly NodeMap Map = new();
        public readonly List<T> Nodes = [];
        public readonly LinkedList<T> NodeOrder = new();

        public readonly HashSet<T> SelectedNodes = [];

        private NodeCanvasConfig Config { get; set; } = new();

        // What holding down the left mouse button is currently doing
        private enum DragMode {
            None, // not held, or something else is using it, such as a slot
            Canvas,
            NodePressed, // a node was pressed, but hasn't been dragged yet
            Node,
            Box
        }

        private DragMode Drag = DragMode.None;
        private bool WasLmbDown = false;
        private Vector2 BoxStart;

        private Dictionary<Node, Vector2> LastDragState; // positions before dragging
        private T SnappingNode = null;
        private Vector2? SnapDelta = null;

        private const float ResizePadding = 20f;

        private const double FocusTimeMillis = 350;
        private DateTime FocusTimeStart = DateTime.MinValue;
        private T FocusNode = null;

        private Slot PendingConnection;
        private (Slot, Slot) SlotPopup = (null, null);

        public NodeCanvas() { }

        public float GetScaling() => Config.Scaling;

        public void SetScaling( float pScale ) => Config.Scaling = pScale;

        public Vector2 GetBaseOffset() => Map.GetBaseOffset();

        private void AddNode( T node, Vector2 position, bool record ) {
            var command = new NodeAddCommand<T, S>( this, node, position );
            if( record ) CommandManager.Add( command );
        }

        public void AddNodeWithinView( T node, Vector2 viewerSize, bool record ) {
            var existing = Map.GetNodeRelaPos( node ); // it was here before, or was already placed
            if( existing != null ) {
                AddNode( node, existing.Value, record );
                return;
            }

            var size = viewerSize / Config.Scaling;
            var area = new Area( -Map.GetBaseOffset() - size * 0.5f, size * 0.95f ); // a bit smaller, to avoid the new node going out of view
            AddNode( node, OccupiedRegion.GetAvailablePosition( Nodes, Map, area ), record );
        }

        public Node GetNode( int id ) => Nodes.FirstOrDefault( x => x.Id == id );

        public IEnumerable<Node> GetChildren( T node ) => Nodes.Where( x => x.ChildOf( node ) );

        public void RemoveNode( T node ) {
            CommandManager.Add( new NodeRemoveCommand<T, S>( this, node ) );
        }

        // Removes a node without recording it, for when something other than the canvas owns the nodes.
        // The position is kept in the map, so that the node returns to the same place if it's added again
        public void DetachNode( T node ) {
            Nodes.Remove( node );
            NodeOrder.Remove( node );
            SelectedNodes.Remove( node );
        }

        // Returns the previous position in the draw order, so that it can be restored later
        public int RemoveFromOrder( T node ) {
            var idx = NodeOrder.TakeWhile( x => x != node ).Count();
            NodeOrder.Remove( node );
            return idx;
        }

        public void InsertInOrder( T node, int idx ) {
            var next = NodeOrder.First;
            for( var i = 0; i < idx && next != null; i++ ) next = next.Next;
            if( next == null ) NodeOrder.AddLast( node );
            else NodeOrder.AddBefore( next, node );
        }

        public void Organize() {
            if( Nodes.Count == 0 ) return;

            var stepCache = new Dictionary<Node, int>();
            var visiting = new HashSet<Node>();
            foreach( var node in Nodes ) GetStepsToRoot( node, stepCache, visiting );

            var levels = stepCache.GroupBy( x => x.Value, y => y.Key ).ToDictionary( x => x.Key, x => x.ToList() );

            var x = 0f;
            foreach( var (level, nodes) in levels ) {
                var width = 100f + nodes.Max( node => node.Style.GetSize().X );
                if( nodes[0].InputsOnRight ) x -= width;

                var y = 0f;
                foreach( var node in nodes ) {
                    Map.SetNodePosition( node, new( x, y ) );
                    y += 100f + node.Style.GetSize().Y;
                }
                if( !nodes[0].InputsOnRight ) x += width;
            }
        }

        private static int GetStepsToRoot( Node node, Dictionary<Node, int> cache, HashSet<Node> visiting ) {
            if( cache.TryGetValue( node, out var _value ) ) return _value;
            if( !visiting.Add( node ) ) return -1; // part of a cycle, ignore this parent

            var parents = node.GetParents();
            cache[node] = parents.Count == 0 ? 0 : parents.Select( x => GetStepsToRoot( x, cache, visiting ) ).Max() + 1;
            return cache[node];
        }

        private void BringToFront( T node ) {
            if( NodeOrder.Remove( node ) ) NodeOrder.AddLast( node );
        }

        public bool FocusOnNode( T node, Vector2? pExtraOfs = null ) {
            FocusTimeStart = DateTime.Now;
            FocusNode = node;
            BringToFront( node ); // in case it's covered by another node
            return Map.FocusOnNode( node, ( pExtraOfs ?? new Vector2( -90, -90 ) ) / GetScaling() );
        }

        public void MoveCanvas( Vector2 pDelta ) => Map.AddBaseOffset( pDelta );

        // The canvas is anchored to the center of the viewer, so move it to keep the nodes at the same place on the screen
        public void Resize( Vector2 prevSize, Vector2 size ) {
            MoveCanvas( ( prevSize - size ) * 0.5f / Config.Scaling );
            KeepSelectedInView( prevSize, size );
        }

        // If the viewer shrinks, move the canvas just enough to still see the selected node. If there are multiple, use the front one
        private void KeepSelectedInView( Vector2 prevSize, Vector2 size ) {
            var node = NodeOrder.LastOrDefault( SelectedNodes.Contains );
            if( node == null || Map.GetNodeScreenPos( node, size * 0.5f + Map.GetBaseOffset() * Config.Scaling, Config.Scaling ) is not Vector2 position ) return;
            if( !IsInView( node, position, new( Vector2.Zero, prevSize ) ) ) return; // wasn't visible before either

            var nodeSize = node.Style.GetSizeScaled( Config.Scaling );
            var target = new Vector2(
                KeepInView( position.X, nodeSize.X, prevSize.X, size.X ),
                KeepInView( position.Y, nodeSize.Y, prevSize.Y, size.Y ) );
            MoveCanvas( ( target - position ) / Config.Scaling );
        }

        private static float KeepInView( float position, float nodeSize, float prevSize, float size ) {
            if( size >= prevSize ) return position;
            var end = Math.Min( position, size - nodeSize - ResizePadding );
            return Math.Max( end, Math.Min( position, ResizePadding ) ); // if it doesn't fit, show the top left
        }

        public void MarkUnneedInitOfs() => Map.MarkUnneedInitOfs();

        // Record the drag once it has ended, no matter how (released, released outside of the viewer, lost focus)
        private void CommitDrag() {
            if( Drag == DragMode.Node || LastDragState == null ) return;
            CommandManager.Add( new NodeMapDragCommand( Map, LastDragState ) );
            LastDragState = null;
        }

        // False if the slot or its node was removed
        private bool IsOnCanvas( Slot slot ) => slot.Node is T node && Nodes.Contains( node ) && ( slot.IsInput ? node.Inputs : node.Outputs ).Contains( slot );

        // The slot, its node, or the connection may have been removed since it was clicked
        private void ClearRemovedConnection() {
            if( PendingConnection != null && !IsOnCanvas( PendingConnection ) ) PendingConnection = null;

            var (source, target) = SlotPopup;
            if( source != null && ( !IsOnCanvas( source ) || !source.GetConnections().Contains( target ) ) ) SlotPopup = (null, null);
        }

        public CanvasDrawFlags Draw(
            Vector2 baseOffset,
            Vector2 viewerOffset,
            Vector2 viewerSize,
            Vector2 initBaseoffset,
            float gridSnapProximity,
            InputPayload inputPayload,
            ImDrawListPtr drawList,
            GridSnapData snapData = null,
            CanvasDrawFlags canvasDrawFlag = CanvasDrawFlags.None ) {

            var canInteract = !canvasDrawFlag.HasFlag( CanvasDrawFlags.NoInteract );
            var viewer = new Area( viewerOffset, viewerSize );

            ClearRemovedConnection();

            // Get this canvas' origin' screenPos   (only scaling for zooming)
            if( Map.CheckNeedInitOfs() ) {
                Map.AddBaseOffset( initBaseoffset );
                Map.MarkUnneedInitOfs();
            }
            var origin = baseOffset + Map.GetBaseOffset() * Config.Scaling;

            if( canInteract ) UpdateSnap( origin, gridSnapProximity, snapData );
            else {
                // The viewer lost focus, so stop moving nodes
                SnapDelta = null;
                SnappingNode = null;
                if( Drag == DragMode.Node ) Drag = DragMode.NodePressed;
            }

            // The whole node can be clicked, but only if there isn't another one on top of it
            var hoveredNode = NodeOrder.LastOrDefault( x =>
                Map.GetNodeScreenPos( x, origin, Config.Scaling ) is Vector2 position &&
                x.Style.CheckPosWithin( position, Config.Scaling, inputPayload.MousePos ) );

            DrawEdges( drawList, origin, viewer );
            var isSlotPressed = DrawNodes( drawList, origin, viewer, inputPayload.MousePos );

            // Input is processed last, since slots only know if they are being used once they've been drawn
            if( canInteract ) {
                UpdateDragMode( inputPayload );
                if( !isSlotPressed ) UpdateSelection( hoveredNode, inputPayload );
            }
            if( !inputPayload.IsMouseLmbDown ) {
                Drag = DragMode.None;
                SnappingNode = null;
            }
            if( canInteract ) {
                if( Drag == DragMode.Box ) UpdateBox( origin, viewer, inputPayload.MousePos );
                canvasDrawFlag |= MoveNodesOrCanvas( inputPayload );
            }
            if( inputPayload.IsMouseRmb ) PendingConnection = null;
            WasLmbDown = inputPayload.IsMouseLmbDown;

            CommitDrag(); // needs to happen after snapping
            DrawSlotPopup();

            return canvasDrawFlag;
        }

        // ========================= DRAWING =========================

        private bool IsInView( T node, Vector2 position, Area viewer ) {
            var end = position + node.Style.GetSizeScaled( Config.Scaling );
            return end.X >= viewer.Start.X && position.X <= viewer.End.X && end.Y >= viewer.Start.Y && position.Y <= viewer.End.Y;
        }

        private void DrawEdges( ImDrawListPtr drawList, Vector2 origin, Area viewer ) {
            foreach( var node in Nodes ) {
                var nodePosition = Map.GetNodeScreenPos( node, origin, Config.Scaling );
                if( !nodePosition.HasValue ) continue;

                foreach( var slot in node.Inputs ) {
                    var connections = slot.GetConnections();
                    if( connections == null || connections.Count == 0 ) continue;
                    foreach( var connection in connections ) {
                        var parentNode = connection.Node;
                        var parentPosition = Map.GetNodeScreenPos( parentNode, origin, Config.Scaling );
                        if( !parentPosition.HasValue ) continue;

                        var startPos = slot.GetSlotPosition( nodePosition.Value, Config.Scaling );
                        var endPos = connection.GetSlotPosition( parentPosition.Value, Config.Scaling );

                        if( !NodeUtils.IsLineIntersectRect( startPos, endPos, viewer ) ) continue;

                        node.DrawEdge(
                            drawList,
                            startPos,
                            endPos,
                            slot,
                            connection,
                            SelectedNodes.Contains( parentNode ),
                            SelectedNodes.Contains( node ),
                            ref SlotPopup
                        );
                    }
                }
            }
        }

        // Returns true if a slot is being pressed
        private bool DrawNodes( ImDrawListPtr drawList, Vector2 origin, Area viewer, Vector2 mousePos ) {
            var focusPercent = ( float )( ( DateTime.Now - FocusTimeStart ).TotalMilliseconds / FocusTimeMillis );
            if( focusPercent > 1f ) FocusNode = null;

            var isSlotPressed = false;
            for( var entry = NodeOrder.First; entry != null; entry = entry.Next ) {
                var node = entry.Value;
                if( Map.GetNodeScreenPos( node, origin, Config.Scaling ) is not Vector2 position || !IsInView( node, position, viewer ) ) continue;

                var isSelected = SelectedNodes.Contains( node );
                node.Draw(
                    isSelected ? position + ( SnapDelta ?? Vector2.Zero ) : position,
                    Config.Scaling,
                    isSelected,
                    FocusNode == node ? focusPercent : -1f,
                    PendingConnection,
                    out PendingConnection );
                if( node.IsSlotPressed ) isSlotPressed = true;

                // Draw conn tether to cursor
                if( PendingConnection?.Node == node ) {
                    var startPos = PendingConnection.GetSlotPosition( position, Config.Scaling );
                    NodeDrawing.DrawEdge( drawList, startPos, mousePos, ImGui.ColorConvertFloat4ToU32( NodeUtils.Colors.NodeEdge ), 1f );
                }
            }
            return isSlotPressed;
        }

        private void DrawSlotPopup() {
            var (source, target) = SlotPopup;
            if( source == null || target == null ) return;

            using var popup = ImRaii.Popup( "SlotPopup" );
            if( popup ) source.DrawPopup( target );
            else SlotPopup = (null, null);
        }

        // ========================= INPUT =========================

        // How far the dragged nodes need to move in order to line up with another node
        private void UpdateSnap( Vector2 origin, float proximity, GridSnapData snapData ) {
            if( SnappingNode == null || snapData == null ) return;

            foreach( var node in Nodes ) {
                if( node == SnappingNode || SelectedNodes.Contains( node ) ) continue;
                if( Map.GetNodeScreenPos( node, origin, Config.Scaling ) is Vector2 position ) snapData.AddUsingPos( position );
            }

            if( Drag != DragMode.Node ) return; // don't snap if the node was only clicked
            if( Map.GetNodeScreenPos( SnappingNode, origin, Config.Scaling ) is Vector2 current ) SnapDelta = snapData.GetClosestSnapPos( current, proximity ) - current;
        }

        // Pressing a node or the canvas is handled in UpdateSelection
        private void UpdateDragMode( InputPayload input ) {
            if( Drag == DragMode.NodePressed ) {
                if( input.LmbDragDelta != null && !input.IsKeyCtrl && !input.IsKeyShift ) {
                    Drag = DragMode.Node;
                    LastDragState = Map.GetState();
                }
            }
            else if( Drag != DragMode.Node && input.IsMouseLmbDown ) {
                if( !input.IsKeyShift ) {
                    if( Drag == DragMode.Box ) Drag = DragMode.Canvas;
                }
                else if( Drag != DragMode.Box ) {
                    Drag = DragMode.Box;
                    BoxStart = input.MousePos;
                }
            }
        }

        private void UpdateSelection( T hoveredNode, InputPayload input ) {
            if( input.IsMouseLmbDown && !WasLmbDown && !input.IsKeyShift ) { // pressed
                if( hoveredNode == null ) {
                    Drag = DragMode.Canvas;
                    return;
                }

                Drag = DragMode.NodePressed;
                if( input.IsKeyCtrl ) {
                    if( !SelectedNodes.Remove( hoveredNode ) ) SelectedNodes.Add( hoveredNode );
                }
                else {
                    if( !SelectedNodes.Contains( hoveredNode ) ) SelectedNodes.Clear(); // otherwise keep the others, since they might be about to be dragged
                    SelectedNodes.Add( hoveredNode );
                    SnappingNode = hoveredNode;
                }
                BringToFront( hoveredNode );
            }
            else if( input.IsMouseLmb && !input.IsALmbDragRelease ) { // released without dragging
                if( hoveredNode == null ) {
                    // Selecting a node can resize the viewer, which moves the node away from the mouse before it's released.
                    // So only clear the selection if the canvas was pressed as well
                    if( Drag == DragMode.Canvas || Drag == DragMode.Box ) SelectedNodes.Clear();
                }
                else if( SelectedNodes.Count > 1 && !input.IsKeyCtrl ) {
                    SelectedNodes.Clear();
                    SelectedNodes.Add( hoveredNode );
                }
            }
        }

        private void UpdateBox( Vector2 origin, Area viewer, Vector2 mousePos ) {
            var box = new Area( BoxStart, mousePos, true );
            T topNode = null;
            foreach( var node in NodeOrder ) {
                if( Map.GetNodeScreenPos( node, origin, Config.Scaling ) is not Vector2 position || !IsInView( node, position, viewer ) ) continue;
                if( node.Style.CheckAreaIntersect( position, Config.Scaling, box ) && SelectedNodes.Add( node ) ) topNode = node;
            }
            if( topNode != null ) BringToFront( topNode );

            ImGui.GetForegroundDrawList().AddRectFilled( box.Start, box.End, ImGui.ColorConvertFloat4ToU32( NodeUtils.AdjustTransparency( NodeUtils.Colors.NodeFg, 0.5f ) ) );
        }

        private CanvasDrawFlags MoveNodesOrCanvas( InputPayload input ) {
            if( Drag == DragMode.Node ) {
                if( input.LmbDragDelta == null ) return CanvasDrawFlags.None;
                MoveSelected( input.LmbDragDelta.Value );
                return CanvasDrawFlags.StateNodeDrag;
            }

            if( SnapDelta != null ) { // just stopped dragging
                MoveSelected( SnapDelta.Value );
                SnapDelta = null;
                return CanvasDrawFlags.StateNodeDrag;
            }

            if( Drag != DragMode.None && Drag != DragMode.Canvas ) return CanvasDrawFlags.None;

            var flags = CanvasDrawFlags.None;
            if( input.LmbDragDelta != null ) {
                Map.AddBaseOffset( input.LmbDragDelta.Value / Config.Scaling );
                flags = CanvasDrawFlags.StateCanvasDrag;
            }
            if( input.MouseWheelValue != 0 ) { // can be more than 1 when scrolling quickly
                Config.Scaling += NodeCanvas.StepScale * input.MouseWheelValue;
                flags = CanvasDrawFlags.StateCanvasDrag;
            }
            return flags;
        }

        private void MoveSelected( Vector2 screenDelta ) {
            foreach( var node in SelectedNodes ) Map.MoveNodeRelaPos( node, screenDelta, Config.Scaling );
        }
    }
}