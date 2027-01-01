using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Data.Command;
using VfxEditor.Ui.NodeGraphViewer.Canvas;
using VfxEditor.Ui.NodeGraphViewer.Commands;
using VfxEditor.Ui.NodeGraphViewer.Nodes;
using VfxEditor.Ui.NodeGraphViewer.Utils;
using VfxEditor.Utils;

namespace VfxEditor.Ui.NodeGraphViewer {
    public class NodeGraphViewer<T, S> where T : Node<S> where S : Slot {
        public readonly NodeCanvas<T, S> Canvas = new();

        private const float UtilsBarHeight = 30f;
        private static readonly Vector2 OrganizePadding = new( 30, 30 );

        private readonly MouseDragState DragState = new();
        private bool IsMouseHoldingViewer = false;
        private bool IsShowingRulerText = false;
        private DateTime? RulerTextLastAppear = null;
        private Vector2? SizeLastKnown = null;
        private string SearchInput = "";
        private bool OrganizeRequested = false;

        public void AddToCanvas( T node, bool record ) => Canvas.AddNodeWithinView( node, SizeLastKnown ?? new( 200, 300 ), record );

        public void Draw( HashSet<ImGuiKey> pExtraKeyboardInputs = null ) => Draw( ImGui.GetCursorScreenPos(), pExtraKeyboardInputs: pExtraKeyboardInputs );

        public void Draw( Vector2 pScreenPos, Vector2? pSize = null, HashSet<ImGuiKey> pExtraKeyboardInputs = null ) {
            var barSize = new Vector2( 0, UtilsBarHeight );
            var size = pSize ?? ImGui.GetContentRegionAvail();
            // Before PreDraw, since that can move the canvas based on the new size
            if( SizeLastKnown != null && SizeLastKnown != size ) Canvas.Resize( SizeLastKnown.Value - barSize, size - barSize );
            SizeLastKnown = size;

            PreDraw();
            if( OrganizeRequested && Canvas.Nodes.Count > 0 ) {
                var prevState = Canvas.Map.GetState();
                Organize();
                CommandManager.Add( new NodeMapDragCommand( Canvas.Map, prevState ) );
            }
            OrganizeRequested = false;

            Area tGraphArea = new( pScreenPos + barSize, size - barSize );
            var tDrawList = ImGui.GetWindowDrawList();

            DrawUtilsBar();
            ImGui.SetCursorScreenPos( tGraphArea.Start );
            DrawGraph( tGraphArea, tDrawList, pExtraKeyboardInputs: pExtraKeyboardInputs );
        }

        // For updating the canvas before anything is drawn or iterated over
        protected virtual void PreDraw() { }

        protected void Organize() {
            Canvas.Organize();
            FocusTopLeft();
        }

        protected void FocusTopLeft() {
            var first = Canvas.Nodes.OrderBy( x => Canvas.Map.GetNodeRelaPos( x ).Value.X ).ThenBy( x => Canvas.Map.GetNodeRelaPos( x ).Value.Y ).First();
            Canvas.MarkUnneedInitOfs();
            Canvas.Map.FocusOnNode( first, ( ImGui.GetContentRegionAvail() * -0.5f + OrganizePadding ) / Canvas.GetScaling() );
        }

        protected virtual void DrawUtilsBar() {
            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                if( ImGui.Button( FontAwesomeIcon.ProjectDiagram.ToIconString() ) ) OrganizeRequested = true;
            }
            UiUtils.Tooltip( "Organize nodes" );

            ImGui.SameLine();
            using var spacing = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing );
            var scaling = ( int )( Canvas.GetScaling() * 100 );
            ImGui.SetNextItemWidth( 50 );
            if( ImGui.DragInt( "##sldScaling", ref scaling, NodeCanvas.StepScale * 100, ( int )( NodeCanvas.MinScale * 100 ), ( int )( NodeCanvas.MaxScale * 100 ), "%d%%" ) ) {
                Canvas.SetScaling( ( float )scaling / 100 );
            }

            ImGui.SameLine();
            DrawNodeSearchBox( pTextBoxWidth: 200 );
        }

        private void DrawGraph( Area pGraphArea, ImDrawListPtr pDrawList, HashSet<ImGuiKey> pExtraKeyboardInputs = null ) {
            using( var padding = ImRaii.PushStyle( ImGuiStyleVar.WindowPadding, Vector2.Zero ) ) {
                ImGui.BeginChild(
                    "nodegraphviewer",
                    pGraphArea.Size,
                    border: true,
                    ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoMove );
            }
            pDrawList.PushClipRect( pGraphArea.Start, pGraphArea.End, true );

            var tSnapData = DrawGraphBg( pGraphArea, Canvas.GetBaseOffset(), Canvas.GetScaling() );
            DrawGraphNodes( pGraphArea, tSnapData, pDrawList, pExtraKeyboardInputs: pExtraKeyboardInputs );
            // Clicking a node focuses its window, which goes away once the mouse moves far enough from it.
            // Focus the graph instead, or it would lose focus and ignore the next click
            if( !ImGui.IsWindowFocused() && ImGui.IsWindowFocused( ImGuiFocusedFlags.ChildWindows | ImGuiFocusedFlags.NoPopupHierarchy ) ) ImGui.SetWindowFocus();
            ImGui.EndChild();
            pDrawList.PopClipRect();
        }

        private void DrawGraphNodes( Area pGraphArea, GridSnapData pSnapData, ImDrawListPtr pDrawList, HashSet<ImGuiKey> pExtraKeyboardInputs = null ) {
            ImGui.SetCursorScreenPos( pGraphArea.Start );

            // check if mouse within viewer, and if mouse is holding on viewer.
            InputPayload tInputPayload = new( DragState );
            tInputPayload.CaptureInput( pExtraKeyboardInputs: pExtraKeyboardInputs );
            var tIsWithinViewer = pGraphArea.CheckPosIsWithin( tInputPayload.MousePos );
            IsMouseHoldingViewer = tInputPayload.IsMouseLmbDown && ( tIsWithinViewer || IsMouseHoldingViewer );

            if( tIsWithinViewer ) { tInputPayload.CaptureMouseWheel(); }
            if( IsMouseHoldingViewer ) { tInputPayload.CaptureMouseDragDelta(); }

            var tRes = Canvas.Draw(
                                    pGraphArea.Center,
                                    pGraphArea.Start,
                                    pGraphArea.Size,
                                    -1 * pGraphArea.Size / 2,
                                    Plugin.Configuration.NodeGraphGridSnapProximity,
                                    tInputPayload,
                                    pDrawList,
                                    snapData: pSnapData,
                                    canvasDrawFlag: ( ImGui.IsWindowFocused( ImGuiFocusedFlags.ChildWindows ) && ( IsMouseHoldingViewer || tIsWithinViewer ) )
                                                     ? CanvasDrawFlags.None
                                                     : CanvasDrawFlags.NoInteract
                                    );
            if( tRes.HasFlag( CanvasDrawFlags.StateNodeDrag ) || tRes.HasFlag( CanvasDrawFlags.StateCanvasDrag ) ) {
                IsShowingRulerText = true;
                RulerTextLastAppear = DateTime.Now;
            }
            // Snap lines
            DrawSnapLine( pGraphArea, pSnapData );
        }

        private GridSnapData DrawGraphBg( Area pArea, Vector2 pOffset, float pCanvasScale ) {
            GridSnapData tGridSnap = new();
            ImGui.SetCursorScreenPos( pArea.Start );

            // Grid only adjusts to half of viewer size change,
            // When the viewer's size change, its midpoint only moves a distance of half the size change.
            // The canvas is anchored/offseted to the midpoint of viewer. Hence the canvas also moves half of size change.
            // And the grid should move along with the canvas (grid displays canvas's plane afterall, not the viewer),
            // honestly good luck with this.
            NodeDrawing.DrawGrid( ImGui.GetWindowDrawList(), pArea, pArea.Start + pOffset * pCanvasScale + pArea.Size * 0.5f, pCanvasScale, tGridSnap );

            if( IsShowingRulerText ) {
                var tTransMax = 0.2f;
                float tTrans = 1;
                if( RulerTextLastAppear.HasValue )
                    tTrans = tTransMax - ( ( float )( DateTime.Now - RulerTextLastAppear.Value ).TotalMilliseconds / Plugin.Configuration.NodeGraphTimeForRulerTextFade ) * tTransMax;
                // fade check
                if( tTrans < 0.05f ) {
                    RulerTextLastAppear = null;
                    IsShowingRulerText = false;
                }
            }

            return tGridSnap;
        }

        private static void DrawSnapLine( Area pGraphArea, GridSnapData pSnapData ) {
            var pDrawList = ImGui.GetWindowDrawList();
            // X
            if( pSnapData.LastClosestSnapX != null ) {
                pDrawList.AddLine(
                    new Vector2( pSnapData.LastClosestSnapX.Value, pGraphArea.Start.Y ),
                    new Vector2( pSnapData.LastClosestSnapX.Value, pGraphArea.End.Y ),
                    ImGui.ColorConvertFloat4ToU32( NodeUtils.AdjustTransparency( NodeUtils.Colors.SnapLine, 0.5f ) ),
                    1.0f );
            }
            // Y
            if( pSnapData.LastClosestSnapY != null ) {
                pDrawList.AddLine(
                    new Vector2( pGraphArea.Start.X, pSnapData.LastClosestSnapY.Value ),
                    new Vector2( pGraphArea.End.X, pSnapData.LastClosestSnapY.Value ),
                    ImGui.ColorConvertFloat4ToU32( NodeUtils.AdjustTransparency( NodeUtils.Colors.SnapLine, 0.5f ) ),
                    1.0f );
            }
        }

        private void DrawNodeSearchBox( Vector2? pPUSize = null, float? pTextBoxWidth = null ) {
            var cursor = ImGui.GetCursorScreenPos();

            if( pTextBoxWidth != null ) ImGui.SetNextItemWidth( pTextBoxWidth.Value );
            ImGui.InputTextWithHint( "##NodeSearch", "Search", ref SearchInput, 200 );
            var tIsInputActive = ImGui.IsItemActive();
            var tIsItemPUOpened = false;

            if( SearchInput.Length != 0 && tIsInputActive ) ImGui.OpenPopup( "##searchNodePU" );

            ImGui.SetNextWindowPos( cursor + new Vector2( 0, 25 ) );
            ImGui.SetNextWindowSizeConstraints( new Vector2( 50, 25 ), pPUSize ?? new Vector2( 300, 300 ) );

            if( ImGui.BeginPopup( "##searchNodePU", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.ChildWindow ) ) {
                foreach( var node in Canvas.Nodes.Where( x => x.GetText().Contains( SearchInput, StringComparison.CurrentCultureIgnoreCase ) ) ) {
                    using var _ = ImRaii.PushId( node.Id );
                    if( ImGui.Selectable( node.GetText(), false, ImGuiSelectableFlags.DontClosePopups ) ) Canvas.FocusOnNode( node );
                }
                if( !tIsInputActive && !ImGui.IsWindowFocused() && !tIsItemPUOpened ) ImGui.CloseCurrentPopup();
                ImGui.EndPopup();
            }
        }
    }
}