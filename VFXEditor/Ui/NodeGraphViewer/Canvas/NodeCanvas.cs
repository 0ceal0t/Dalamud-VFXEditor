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

        private bool NodeBeingDragged = false;
        private Dictionary<Node, Vector2> LastDragState;

        private Node SnappingNode = null;
        private Vector2? LastSnapDelta = null;
        private Vector2? SelectAreaPosition = null;

        private FirstClickType FirstClickInDrag = FirstClickType.None;
        private bool IsFirstFrameAfterLmbDown = true;      // specifically for Draw()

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

        public bool FocusOnNode( T node, Vector2? pExtraOfs = null ) {
            FocusTimeStart = DateTime.Now;
            FocusNode = node;
            // Bring to the front, in case it's covered by another node
            if( NodeOrder.Remove( node ) ) NodeOrder.AddLast( node );
            return Map.FocusOnNode( node, ( pExtraOfs ?? new Vector2( -90, -90 ) ) / GetScaling() );
        }

        public void MoveCanvas( Vector2 pDelta ) => Map.AddBaseOffset( pDelta );

        public void MarkUnneedInitOfs() => Map.MarkUnneedInitOfs();

        public NodeInputProcessResult ProcessInputOnNode( T node, bool isCursorWithin, InputPayload inputPayload, bool readClicks ) {
            var isNodeHandleClicked = false;
            var isNodeClicked = false;
            var isMarkedForSelect = false;
            var isMarkedForDeselect = false;
            var isReqqingClearSelect = false;
            var isEscapingMultiselect = false;
            var firstClick = FirstClickType.None;
            var canvasDrawFlags = CanvasDrawFlags.None;

            // Process node select (on lmb release)
            if( readClicks && !isNodeHandleClicked && inputPayload.IsMouseLmb ) {
                if( isCursorWithin ) {
                    isNodeClicked = true;
                    isNodeHandleClicked = true;
                    // single-selecting a node and deselect other node (while in multiselecting)
                    if( !inputPayload.IsKeyCtrl && !inputPayload.IsALmbDragRelease && SelectedNodes.Count > 1 ) {
                        isEscapingMultiselect = true;
                        //pReadClicks = false;
                        isReqqingClearSelect = true;
                        isMarkedForSelect = true;
                    }
                }
            }
            // Process node holding and dragging, except for when multiselecting
            if( inputPayload.IsMouseLmbDown )          // if mouse is hold, and the holding's first pos is within a selected node
            {                                           // then mark state as being dragged
                                                        // as long as the mouse is hold, even if mouse then moving out of node zone
                                                        // First click in drag
                if( !NodeBeingDragged && IsFirstFrameAfterLmbDown ) {
                    if( isCursorWithin && !inputPayload.IsKeyShift ) firstClick = FirstClickType.Node; // shift = selecting an area
                }

                if( !NodeBeingDragged
                    && firstClick != FirstClickType.None
                    && !isNodeHandleClicked ) {
                    isNodeHandleClicked = true;
                    // multi-selecting
                    if( inputPayload.IsKeyCtrl ) {
                        // select (should be true, regardless of node's select status)
                        isMarkedForSelect = true;
                        // remove (process selecting first, then deselecting the node)
                        if( SelectedNodes.Contains( node ) ) isMarkedForDeselect = true;
                    }
                    // single-selecting new node
                    else     // don't check if node is alrady selected here
                    {
                        SnappingNode = node;
                        if( !SelectedNodes.Contains( node ) ) isReqqingClearSelect = true;
                        isMarkedForSelect = true;
                    }
                }

                // determine node drag
                if( !NodeBeingDragged
                    && FirstClickInDrag == FirstClickType.Node
                    && !inputPayload.IsKeyCtrl
                    && !inputPayload.IsKeyShift ) {
                    if( inputPayload.LmbDragDelta != null ) {
                        NodeBeingDragged = true;
                        LastDragState = Map.GetState();
                    }
                }
            }

            NodeInputProcessResult tRes = new() {
                IsNodeHandleClicked = isNodeHandleClicked,
                ReadClicks = readClicks,
                IsNodeClicked = isNodeClicked,
                FirstClick = firstClick,
                DrawFlags = canvasDrawFlags,
                IsMarkedForSelect = isMarkedForSelect,
                IsMarkedForDeselect = isMarkedForDeselect,
                IsReqqingClearSelect = isReqqingClearSelect,
                IsEscapingMultiselect = isEscapingMultiselect
            };

            return tRes;
        }

        // Record the drag once it has ended, no matter how (released, released outside of the viewer, lost focus)
        private void CommitDrag() {
            if( NodeBeingDragged || LastDragState == null ) return;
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

        public CanvasDrawFlags ProcessInputOnCanvas( InputPayload inputPayload, CanvasDrawFlags canvasDrawFlagIn ) {
            var canvasDrawFlags = CanvasDrawFlags.None;
            // Mouse drag
            if( inputPayload.LmbDragDelta.HasValue ) {
                Map.AddBaseOffset( inputPayload.LmbDragDelta.Value / Config.Scaling );
                canvasDrawFlags |= CanvasDrawFlags.StateCanvasDrag;
            }
            // Mouse wheel zooming
            if( !canvasDrawFlagIn.HasFlag( CanvasDrawFlags.NoCanvasZooming ) ) {
                if( inputPayload.MouseWheelValue != 0 ) { // can be more than 1 when scrolling quickly
                    Config.Scaling += NodeCanvas.StepScale * inputPayload.MouseWheelValue;
                    canvasDrawFlags |= CanvasDrawFlags.StateCanvasDrag;
                }
            }
            return canvasDrawFlags;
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

            var isAnyNodeHandleClicked = false;
            var isReadingClicksOnNode = true;
            var isAnyNodeClicked = false;
            var isAnySelectedNodeInteracted = false;
            var isAnySlotPressed = false;
            Area selectScreenArea = null;
            Vector2? snapDelta = null;

            ClearRemovedConnection();

            var focusPercent = ( float )( ( DateTime.Now - FocusTimeStart ).TotalMilliseconds / FocusTimeMillis );
            if( focusPercent > 1f ) FocusNode = null;

            // Get this canvas' origin' screenPos   (only scaling for zooming)
            if( Map.CheckNeedInitOfs() ) {
                Map.AddBaseOffset( initBaseoffset );
                Map.MarkUnneedInitOfs();
            }
            var tCanvasOSP = baseOffset + Map.GetBaseOffset() * Config.Scaling;

            if( canvasDrawFlag.HasFlag( CanvasDrawFlags.NoInteract ) )     // clean up stuff in case viewer is involuntarily lose focus, to avoid potential accidents.
            {
                LastSnapDelta = null;
                SnappingNode = null;
                NodeBeingDragged = false;
            }

            // Capture selectArea
            if( !canvasDrawFlag.HasFlag( CanvasDrawFlags.NoInteract ) ) {
                // Capture selectAreaOSP
                if( !NodeBeingDragged && inputPayload.IsKeyShift && inputPayload.IsMouseLmbDown ) {
                    if( !SelectAreaPosition.HasValue ) SelectAreaPosition = inputPayload.MousePos;
                }
                else SelectAreaPosition = null;

                // Capture selectArea
                if( SelectAreaPosition != null ) {
                    selectScreenArea = new( SelectAreaPosition.Value, inputPayload.MousePos, true );
                }
            }

            // Populate snap data
            if( !canvasDrawFlag.HasFlag( CanvasDrawFlags.NoInteract ) ) {
                foreach( var node in Nodes ) {
                    var tNodeOSP = Map.GetNodeScreenPos( node, tCanvasOSP, Config.Scaling );
                    if( tNodeOSP == null ) continue;
                    if( SnappingNode != null && node != SnappingNode && !SelectedNodes.Contains( node ) )  // avoid snapping itself & selected nodess
                    {
                        snapData?.AddUsingPos( tNodeOSP.Value );
                    }
                }
                // Get snap delta
                if( SnappingNode != null && NodeBeingDragged ) { // don't snap if the node was only clicked
                    var tNodeOSP = Map.GetNodeScreenPos( SnappingNode, tCanvasOSP, Config.Scaling );
                    Vector2? tSnapOSP = null;
                    if( tNodeOSP.HasValue )
                        tSnapOSP = snapData?.GetClosestSnapPos( tNodeOSP.Value, gridSnapProximity );
                    if( tSnapOSP.HasValue )
                        snapDelta = tSnapOSP.Value - tNodeOSP;
                    LastSnapDelta = snapDelta;
                }
            }

            var firstClickScanRes = FirstClickType.None;

            // Draw edges
            foreach( var node in Nodes ) {
                var nodePosition = Map.GetNodeScreenPos( node, tCanvasOSP, Config.Scaling );
                if( !nodePosition.HasValue ) continue;

                foreach( var slot in node.Inputs ) {
                    var connections = slot.GetConnections();
                    if( connections == null || connections.Count == 0 ) continue;
                    foreach( var connection in connections ) {
                        var parentNode = connection.Node;
                        var parentPosition = Map.GetNodeScreenPos( parentNode, tCanvasOSP, Config.Scaling );
                        if( !parentPosition.HasValue ) continue;

                        var startPos = slot.GetSlotPosition( nodePosition.Value, Config.Scaling );
                        var endPos = connection.GetSlotPosition( parentPosition.Value, Config.Scaling );

                        if( !NodeUtils.IsLineIntersectRect( startPos, endPos, new( viewerOffset, viewerSize ) ) ) continue;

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

            // The whole node can be clicked, but only if there isn't another one on top of it
            var hoveredNode = NodeOrder.LastOrDefault( x =>
                Map.GetNodeScreenPos( x, tCanvasOSP, Config.Scaling ) is Vector2 position &&
                x.Style.CheckPosWithin( position, Config.Scaling, inputPayload.MousePos ) );

            // Draw nodes
            Stack<LinkedListNode<T>> nodeToFocus = new();
            Stack<T> nodeToSelect = new();
            List<T> nodeToDeselect = [];
            HashSet<T> nodesReqqingClearSelect = [];
            var isEscapingMultiselect = false;
            for( var znode = NodeOrder.First; znode != null; znode = znode?.Next ) {
                if( znode == null ) break;
                var node = znode.Value;
                var nodePosition = Map.GetNodeScreenPos( node, tCanvasOSP, Config.Scaling );
                if( nodePosition == null ) continue;

                // Skip rendering if node is out of view
                if( ( ( nodePosition.Value.X + node.Style.GetSizeScaled( GetScaling() ).X ) < viewerOffset.X || nodePosition.Value.X > viewerOffset.X + viewerSize.X )
                    || ( ( nodePosition.Value.Y + node.Style.GetSizeScaled( GetScaling() ).Y ) < viewerOffset.Y || nodePosition.Value.Y > viewerOffset.Y + viewerSize.Y ) ) {
                    continue;
                }

                // Process input on node
                // We record the inputs of each individual node.
                // Then, we evaluate those recorded inputs in context of z-order, determining which one we need and which we don't.
                if( !canvasDrawFlag.HasFlag( CanvasDrawFlags.NoInteract ) ) {
                    // Process input on node    (tIsNodeHandleClicked, pReadClicks, tIsNodeClicked, tFirstClick)
                    var t = ProcessInputOnNode( node, node == hoveredNode, inputPayload, isReadingClicksOnNode );
                    if( t.FirstClick != FirstClickType.None ) firstClickScanRes = t.FirstClick;
                    if( t.IsEscapingMultiselect ) isEscapingMultiselect = true;
                    if( t.IsNodeHandleClicked ) {
                        isAnyNodeHandleClicked = t.IsNodeHandleClicked;
                    }
                    if( t.IsNodeHandleClicked && inputPayload.IsMouseLmbDown ) {
                        // Queue the focus nodes
                        if( znode != null ) {
                            nodeToFocus.Push( znode );
                        }
                    }
                    isReadingClicksOnNode = t.ReadClicks;
                    if( t.IsNodeClicked ) {
                        isAnyNodeClicked = true;
                        if( SelectedNodes.Contains( node ) ) isAnySelectedNodeInteracted = true;
                    }
                    canvasDrawFlag |= t.DrawFlags;

                    if( t.IsMarkedForSelect ) {
                        if( inputPayload.IsMouseLmbDown ) {
                            if( inputPayload.IsKeyCtrl || nodeToSelect.Count == 0 ) nodeToSelect.Push( node );
                            else if( nodeToSelect.Count != 0 ) {
                                nodeToSelect.Pop();
                                nodeToSelect.Push( node );
                            }
                        }
                        else if( inputPayload.IsMouseLmb && t.IsEscapingMultiselect ) {
                            nodeToSelect.TryPop( out var _ );
                            nodeToSelect.Push( node );
                        }
                    }
                    if( t.IsMarkedForDeselect ) {
                        nodeToDeselect.Add( node );
                    }
                    if( t.IsReqqingClearSelect ) nodesReqqingClearSelect.Add( node );

                    // Select using selectArea
                    if( selectScreenArea != null && !NodeBeingDragged && FirstClickInDrag != FirstClickType.Node ) {
                        if( node.Style.CheckAreaIntersect( nodePosition.Value, Config.Scaling, selectScreenArea ) ) {
                            if( SelectedNodes.Add( node ) && znode != null ) nodeToFocus.Push( znode );
                        }
                    }
                }

                // Draw using NodeOSP
                node.Draw(
                    snapDelta != null && SelectedNodes.Contains( node ) ? nodePosition.Value + snapDelta.Value : nodePosition.Value,
                    Config.Scaling,
                    SelectedNodes.Contains( node ),
                    FocusNode == node ? focusPercent : -1f,
                    PendingConnection,
                    out PendingConnection );
                if( node.IsSlotPressed ) isAnySlotPressed = true;

                // Draw conn tether to cursor
                if( PendingConnection?.Node == node ) {
                    var startPos = PendingConnection.GetSlotPosition( nodePosition.Value, Config.Scaling );
                    var endPos = inputPayload.MousePos;
                    NodeDrawing.DrawEdge( drawList, startPos, endPos, ImGui.ColorConvertFloat4ToU32( NodeUtils.Colors.NodeEdge ), 1f );
                }
            }

            if( !inputPayload.IsMouseLmbDown ) {
                NodeBeingDragged = false;
                SnappingNode = null;
            }

            // Using a slot shouldn't affect which nodes are selected, even if it's on top of another node
            if( isAnySlotPressed ) {
                nodeToFocus.Clear();
                nodeToSelect.Clear();
                nodeToDeselect.Clear();
                isEscapingMultiselect = false;
                firstClickScanRes = FirstClickType.None;
                SnappingNode = null;
            }

            // Node interaction z-order process (order of op: clearing > selecting > deselecting)
            if( nodeToSelect.Count != 0 ) canvasDrawFlag |= CanvasDrawFlags.NoCanvasDrag;
            if( nodeToFocus.TryPeek( out var topF ) && nodesReqqingClearSelect.Contains( topF.Value )
                || isEscapingMultiselect )      // only accept a clear-select-req from a node that is on top of the focus queue
            {
                SelectedNodes.Clear();
            }
            foreach( var tId in nodeToSelect ) SelectedNodes.Add( tId );
            foreach( var tId in nodeToDeselect ) SelectedNodes.Remove( tId );

            // Bring to focus (only get the top node)
            if( nodeToFocus.Count != 0 ) {
                var zFocusNode = nodeToFocus.Pop();
                if( zFocusNode != null ) {
                    NodeOrder.Remove( zFocusNode );
                    NodeOrder.AddLast( zFocusNode );
                }
            }
            if( inputPayload.IsMouseRmb ) PendingConnection = null;

            // Capture drag's first click. State Body or Handle can only be accessed from state None.
            if( inputPayload.IsMouseLmb ) FirstClickInDrag = FirstClickType.None;
            else if( inputPayload.IsMouseLmbDown && FirstClickInDrag == FirstClickType.None && firstClickScanRes != FirstClickType.None )
                FirstClickInDrag = firstClickScanRes;

            if( !canvasDrawFlag.HasFlag( CanvasDrawFlags.NoInteract )
                && inputPayload.IsMouseLmb
                && ( !isAnyNodeHandleClicked && ( inputPayload.LmbDragDelta == null ) )
                && !inputPayload.IsALmbDragRelease
                && !isAnySelectedNodeInteracted
                && !isAnySlotPressed ) {
                SelectedNodes.Clear();
            }


            // Draw selectArea
            if( !canvasDrawFlag.HasFlag( CanvasDrawFlags.NoInteract ) && selectScreenArea != null ) {
                ImGui.GetForegroundDrawList().AddRectFilled(
                    selectScreenArea.Start, selectScreenArea.End,
                    ImGui.ColorConvertFloat4ToU32( NodeUtils.AdjustTransparency( NodeUtils.Colors.NodeFg, 0.5f ) ) );
            }

            if( !canvasDrawFlag.HasFlag( CanvasDrawFlags.NoInteract ) ) {
                // Drag selected node
                if( NodeBeingDragged
                    && inputPayload.LmbDragDelta.HasValue
                    && !canvasDrawFlag.HasFlag( CanvasDrawFlags.NoNodeDrag ) ) {
                    foreach( var id in SelectedNodes ) {
                        Map.MoveNodeRelaPos(
                            id,
                            inputPayload.LmbDragDelta.Value,
                            Config.Scaling );
                    }
                    canvasDrawFlag |= CanvasDrawFlags.StateNodeDrag;
                }
                // Snap if available
                else if( !NodeBeingDragged
                         && LastSnapDelta != null
                         && ( !canvasDrawFlag.HasFlag( CanvasDrawFlags.NoNodeDrag ) || !canvasDrawFlag.HasFlag( CanvasDrawFlags.NoNodeSnap ) ) ) {
                    foreach( var id in SelectedNodes ) {
                        Map.MoveNodeRelaPos(
                            id,
                            LastSnapDelta.Value,
                            Config.Scaling );
                    }
                    LastSnapDelta = null;
                    canvasDrawFlag |= CanvasDrawFlags.StateNodeDrag;
                }
                // Process input on canvas
                if( !canvasDrawFlag.HasFlag( CanvasDrawFlags.NoCanvasInteraction )
                    && !canvasDrawFlag.HasFlag( CanvasDrawFlags.NoCanvasDrag )
                    && !isAnyNodeClicked
                    && FirstClickInDrag == FirstClickType.None
                    && SelectAreaPosition == null ) {
                    canvasDrawFlag |= ProcessInputOnCanvas( inputPayload, canvasDrawFlag );
                }
            }

            CommitDrag(); // needs to happen after snapping

            if( SlotPopup.Item1 != null && SlotPopup.Item2 != null ) {
                using var popup = ImRaii.Popup( "SlotPopup" );
                if( popup ) {
                    SlotPopup.Item1.DrawPopup( SlotPopup.Item2 );
                }
                else SlotPopup = (null, null);
            }

            // First frame after lmb down. Leave this at the bottom (end of frame drawing).
            if( inputPayload.IsMouseLmb ) IsFirstFrameAfterLmbDown = true;
            else if( inputPayload.IsMouseLmbDown ) IsFirstFrameAfterLmbDown = false;

            return canvasDrawFlag;
        }

        public enum FirstClickType {
            None = 0,
            Node = 1
        }

        public struct NodeInputProcessResult {
            public bool IsNodeHandleClicked = false;
            public bool IsNodeClicked = false;
            public bool IsMarkedForSelect = false;
            public bool IsMarkedForDeselect = false;
            public bool IsReqqingClearSelect = false;
            public bool IsEscapingMultiselect = false;
            public FirstClickType FirstClick = FirstClickType.None;
            public CanvasDrawFlags DrawFlags = CanvasDrawFlags.None;
            public bool ReadClicks = false;
            public NodeInputProcessResult() { }
        }
    }
}