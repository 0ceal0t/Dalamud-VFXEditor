using Dalamud.Bindings.ImGui;
using Dalamud.Bindings.ImPlot;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Data;
using VfxEditor.Data.Command;
using VfxEditor.Data.Command.ListCommands;
using VfxEditor.DirectX;
using VfxEditor.Formats.AvfxFormat.Assign;
using VfxEditor.Formats.AvfxFormat.Base;
using VfxEditor.Parsing;
using VfxEditor.Utils;
using static VfxEditor.Formats.AvfxFormat.Base.Enums;

namespace VfxEditor.Formats.AvfxFormat.Curve.Lines {
    public enum LinesAssigned {
        None,
        Some,
        All
    }

    public class LineEditorGroup {
        public readonly AvfxFile File; // only used for color

        public readonly string Name;
        public readonly List<AvfxCurveData> Curves;
        public IEnumerable<AvfxCurveData> AssignedCurves => Curves.Where( x => x.IsAssigned() );
        public readonly AvfxDrawable? ConnectType;

        public readonly int RenderId = RenderInstance.NewId;

        private const float SelectedLineScale = 1.5f;
        private const float SelectedBorderSize = 1.5f;

        private static readonly CurveBehavior[] CurveBehaviorOptions = Enum.GetValues<CurveBehavior>();
        private static readonly RandomType[] RandomTypeOptions = Enum.GetValues<RandomType>();
        private static readonly Vector4[] LineColors = [ // TODO
            new( 1, 1, 0, 1),
            new( 0, 1, 1, 1),
            new( 1, 0, 1, 1),
        ];

        public LinesAssigned Assigned {
            get {
                var numAssigned = AssignedCurves.Count();
                if( numAssigned == 0 ) return LinesAssigned.None;
                else if( numAssigned == Curves.Count ) return LinesAssigned.All;
                return LinesAssigned.Some;
            }
        }

        private bool DrawOnce = false;
        private bool IsColor => Curves.Count == 1 && Curves[0].IsColor;
        private AvfxCurveData? ColorCurve => IsColor ? Curves[0] : null;

        private readonly List<AvfxCurveKey> Selected = [];
        private AvfxCurveKey? PrimaryKey => Selected.Count == 0 ? null : Selected[0];

        private bool PrevClickState = false;
        private DateTime PrevClickTime = DateTime.Now;

        private bool Editing = false;

        private ImPlotPoint SavedPoint = new();

        public LineEditorGroup( AvfxCurveData curve, AvfxFile file = null ) {
            File = file;
            Name = curve.Name;
            Curves = [curve];
        }

        public LineEditorGroup( string name, List<AvfxCurveData> curves, AvfxDrawable? connectType, AvfxFile file = null ) {
            File = file;
            Name = name;
            Curves = curves;
            ConnectType = connectType;
        }

        public void Draw() {
            ConnectType?.Draw();
            DrawTable();
            using( ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing ) ) {
                ImGui.Separator();
            }
            DrawEditor();
        }

        private void DrawTable() {
            var height = ( ImGui.GetFrameHeightWithSpacing() + 3 ) * ( Curves.Count + 1 );

            using var _ = ImRaii.PushId( "##Table" );
            using var style = ImRaii.PushStyle( ImGuiStyleVar.CellPadding, new Vector2( 4, 4 ) );
            using var padding = ImRaii.PushStyle( ImGuiStyleVar.WindowPadding, new Vector2( 0, 0 ) );
            using var child = ImRaii.Child( "Child", new( -1, height ), false );
            using var table = ImRaii.Table( "Table", 5,
                ImGuiTableFlags.RowBg | ImGuiTableFlags.NoHostExtendX | ImGuiTableFlags.ScrollY | ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.PadOuterX | ImGuiTableFlags.NoSavedSettings );
            if( !table ) return;

            padding.Dispose();

            ImGui.TableSetupScrollFreeze( 0, 1 );

            ImGui.TableSetupColumn( "##Check", ImGuiTableColumnFlags.None, -1 );
            ImGui.TableSetupColumn( "##Name", ImGuiTableColumnFlags.None, -1 );

            ImGui.TableSetupColumn( "Pre Behavior", ImGuiTableColumnFlags.WidthStretch, -1 );
            ImGui.TableSetupColumn( "Post Behavior", ImGuiTableColumnFlags.WidthStretch, -1 );
            ImGui.TableSetupColumn( "Random Type", ImGuiTableColumnFlags.WidthStretch, -1 );

            ImGui.TableHeadersRow();

            foreach( var (curve, idx) in Curves.WithIndex() ) {
                ImGui.TableNextRow();
                using var __ = ImRaii.PushId( idx );

                ImGui.TableNextColumn();
                var assigned = curve.IsAssigned();
                using( var locked = ImRaii.Disabled( curve.Locked && curve.IsAssigned() ) ) {
                    if( ImGui.Checkbox( "##Assigned", ref assigned ) ) CommandManager.Add( new AvfxAssignCommand( curve, assigned, recurse: true ) );
                }

                using var disabled = ImRaii.Disabled( !curve.IsAssigned() );

                ImGui.TableNextColumn();
                ImGui.Text( curve.Name );

                ImGui.TableNextColumn();
                ImGui.SetNextItemWidth( ImGui.GetContentRegionAvail().X );
                if( UiUtils.EnumComboBox( "##Pre", CurveBehaviorOptions, curve.PreBehavior.Value, out var newPre ) ) {
                    CommandManager.Add( new ParsedSimpleCommand<CurveBehavior>( curve.PreBehavior.Parsed, newPre ) );
                }

                ImGui.TableNextColumn();
                ImGui.SetNextItemWidth( ImGui.GetContentRegionAvail().X );
                if( UiUtils.EnumComboBox( "##Post", CurveBehaviorOptions, curve.PostBehavior.Value, out var newPost ) ) {
                    CommandManager.Add( new ParsedSimpleCommand<CurveBehavior>( curve.PostBehavior.Parsed, newPost ) );
                }

                ImGui.TableNextColumn();
                if( curve.Type != CurveType.Color ) {
                    ImGui.SetNextItemWidth( ImGui.GetContentRegionAvail().X );
                    if( UiUtils.EnumComboBox( "##Random", RandomTypeOptions, curve.Random.Value, out var newRandom ) ) {
                        CommandManager.Add( new ParsedSimpleCommand<RandomType>( curve.Random.Parsed, newRandom ) );
                    }
                }
            }
        }

        private void DrawControls( out bool fit ) {
            var canPaste = LineEditorClipboard.CanPaste( IsColor );

            using( var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing ) )
            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                fit = ImGui.Button( $"{FontAwesomeIcon.ExpandArrowsAlt.ToIconString()}" );
                UiUtils.Tooltip( "Fit view to curves" );

                ImGui.SameLine();
                if( ImGui.Button( $"{FontAwesomeIcon.Copy.ToIconString()}" ) ) Copy();
                UiUtils.Tooltip( "Copy keys" );

                ImGui.SameLine();
                if( UiUtils.DisabledButton( $"{FontAwesomeIcon.Paste.ToIconString()}", canPaste ) ) Paste();
                UiUtils.Tooltip( "Paste keys (adds to existing keys)" );

                ImGui.SameLine();
                if( UiUtils.DisabledButton( $"{FontAwesomeIcon.ArrowRightToBracket.ToIconString()}", canPaste ) ) Replace();
                UiUtils.Tooltip( "Replace keys with copied keys" );

                ImGui.SameLine();
                if( UiUtils.RemoveButton( $"{FontAwesomeIcon.Times.ToIconString()}" ) ) Clear();
                UiUtils.Tooltip( "Clear all keys" );
            }

            if( Curves.Any( x => x.Type == CurveType.Angle ) ) {
                ImGui.SameLine();
                if( ImGui.RadioButton( "Radians", !Plugin.Configuration.UseDegreesForAngles ) ) {
                    Plugin.Configuration.UseDegreesForAngles = false;
                    Plugin.Configuration.Save();
                }
                ImGui.SameLine();
                if( ImGui.RadioButton( "Degrees", Plugin.Configuration.UseDegreesForAngles ) ) {
                    Plugin.Configuration.UseDegreesForAngles = true;
                    Plugin.Configuration.Save();
                }
            }

            ImGui.SameLine();
            UiUtils.IconText( FontAwesomeIcon.InfoCircle, true );
            if( ImGui.IsItemHovered() ) DrawHelp();

            foreach( var curve in AssignedCurves ) {
                foreach( var (key, idx) in curve.Keys.WithIndex() ) {
                    if( idx > 0 && key.DisplayX < curve.Keys[idx - 1].DisplayX ) {
                        // Two points in the wrong order
                        ImGui.SameLine();
                        if( UiUtils.RemoveButton( "Sort" ) ) {
                            var commands = new List<ICommand>();
                            foreach( var x in AssignedCurves ) x.Sort( commands );
                            CommandManager.Add( new CompoundCommand( commands, UpdateRender ) );
                        }
                        return;
                    }
                }
            }
        }

        private static void DrawHelp() {
            ImGui.BeginTooltip();

            var color = UiUtils.PARSED_GREEN;
            using( ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( ImGui.GetStyle().ItemInnerSpacing.X, ImGui.GetStyle().ItemSpacing.Y ) ) ) {
                ImGui.TextColored( color, "Ctrl+Left Click" );
                ImGui.SameLine();
                ImGui.Text( "to add a new point" );

                ImGui.TextColored( color, "Left Click" );
                ImGui.SameLine();
                ImGui.Text( "to select a point" );

                ImGui.Text( "Hold" );
                ImGui.SameLine();
                ImGui.TextColored( color, "Shift" );
                ImGui.SameLine();
                ImGui.Text( "to select multiple points" );
            }

            ImGui.EndTooltip();
        }

        public void DrawEditor() {
            DrawControls( out var fit );

            using var _ = ImRaii.PushId( "##Lines" );

            Selected.RemoveAll( x => !Curves.Contains( x.Curve ) || !x.Curve.IsAssigned() || !x.Curve.Keys.Contains( x ) );

            if( !DrawOnce ) {
                fit = true;
                DrawOnce = true;
            }

            var height = ImGui.GetContentRegionAvail().Y - ( 3 * ImGui.GetFrameHeightWithSpacing() + 5 );
            if( fit ) ImPlot.SetNextAxesToFit();
            ImPlot.PushStyleVar( ImPlotStyleVar.FitPadding, new Vector2( 0.5f, 0.5f ) );
            using( var plot = ImRaii.Plot( $"##CurveEditor{RenderId}", new Vector2( -1, height ), ImPlotFlags.NoMenus | ImPlotFlags.NoTitle ) ) {
                if( plot ) DrawPlot();
            }

            ImPlot.PopStyleVar( 1 );

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 5 );
            PrimaryKey?.Draw( this );
        }

        private void DrawPlot() {
            if( IsColor ) {
                ImPlot.SetupAxisLimits( ImAxis.Y1, -1, 1, ImPlotCond.Always );
                ImPlot.SetupAxisLimitsConstraints( ImAxis.X1, 0, double.MaxValue - 1 );
            }

            ImPlot.SetupLegend( ImPlotLocation.NorthWest, ImPlotLegendFlags.NoButtons );
            ImPlot.SetupAxes( "Frame", "", ImPlotAxisFlags.None, IsColor ? ImPlotAxisFlags.Lock | ImPlotAxisFlags.NoGridLines | ImPlotAxisFlags.NoDecorations | ImPlotAxisFlags.NoLabel : ImPlotAxisFlags.NoLabel );

            var clickState = IsHovering() && ImGui.IsMouseDown( ImGuiMouseButton.Left );

            var draggingAnyPoint = false;
            var dragPointId = 0;
            var limits = ImPlot.GetPlotLimits();
            foreach( var (curve, curveIdx) in Curves.WithIndex() ) {
                if( !curve.IsAssigned() || curve.Keys.Count == 0 ) continue;

                var lineColor = GetLineColor( curve, curveIdx );
                DrawCurve( curve, curveIdx, limits, lineColor );
                DrawGradient();
                foreach( var key in curve.Keys ) draggingAnyPoint |= DrawKey( key, ++dragPointId, lineColor );
            }

            var stoppedDragging = Editing && !draggingAnyPoint;
            if( stoppedDragging ) StopDragging();

            // Selecting point [Left Click]
            // want to ignore if going to drag points around, so only process if click+release is less than 200 ms
            var processClick = !clickState && PrevClickState && ( DateTime.Now - PrevClickTime ).TotalMilliseconds < 200;
            if( !draggingAnyPoint && !stoppedDragging && processClick && !ImGui.GetIO().KeyCtrl && IsHovering() && !ImGui.IsAnyItemActive() && ImGui.IsWindowFocused() ) SingleSelect();

            // Inserting point [Ctrl + Left Click]
            if( ImGui.IsMouseClicked( ImGuiMouseButton.Left ) && ImGui.GetIO().KeyCtrl && IsHovering() && ImGui.IsWindowFocused() ) NewPoint();
            using( var popup = ImRaii.Popup( "NewPointPopup" ) ) {
                if( popup ) {
                    foreach( var curve in AssignedCurves ) {
                        if( ImGui.Selectable( curve.GetText() ) ) NewPoint( curve, SavedPoint );
                    }
                }
            }

            if( clickState && !PrevClickState ) PrevClickTime = DateTime.Now;
            PrevClickState = clickState;
        }

        private void DrawCurve( AvfxCurveData curve, int curveIdx, ImPlotRect limits, Vector4 lineColor ) {
            curve.GetDrawLine( limits.X.Min, limits.X.Max, out var xs, out var ys, out var preXs, out var preYs, out var postXs, out var postYs );

            var lineWidth = ( float )Plugin.Configuration.CurveEditorLineWidth;
            if( !IsColor && Selected.Any( x => x.Curve == curve ) ) lineWidth *= SelectedLineScale;

            var behaviorColor = lineColor with { W = lineColor.W * 0.35f };
            PlotLine( $"##Pre{curveIdx}", preXs, preYs, behaviorColor, lineWidth, ImPlotItemFlags.NoFit );
            PlotLine( $"##Post{curveIdx}", postXs, postYs, behaviorColor, lineWidth, ImPlotItemFlags.NoFit );

            ImPlot.HideNextItem( false, ImPlotCond.Once );
            PlotLine( curve.Name, xs, ys, lineColor, lineWidth );
        }

        // Returns true if the point is being dragged
        private bool DrawKey( AvfxCurveKey key, int dragPointId, Vector4 lineColor ) {
            var isSelected = Selected.Contains( key );

            var pointSize = PrimaryKey == key ? Plugin.Configuration.CurveEditorPrimarySelectedSize : ( isSelected ? Plugin.Configuration.CurveEditorSelectedSize : Plugin.Configuration.CurveEditorPointSize );
            if( IsColor ) ImPlot.GetPlotDrawList().AddCircleFilled( ImPlot.PlotToPixels( key.Point ), pointSize + Plugin.Configuration.CurveEditorColorRingSize, Invert( key.Color ) );
            else if( isSelected ) {
                ImPlot.PushPlotClipRect();
                ImPlot.GetPlotDrawList().AddCircleFilled( ImPlot.PlotToPixels( key.Point ), pointSize + SelectedBorderSize, 0xFFFFFFFF );
                ImPlot.PopPlotClipRect();
            }

            var x = key.DisplayX;
            var y = key.DisplayY;
            if( !ImPlot.DragPoint( dragPointId, ref x, ref y, IsColor ? new Vector4( key.Color, 1 ) : lineColor, pointSize, ImPlotDragToolFlags.Delayed ) ) return false;

            if( !isSelected ) Select( key );
            if( !Editing ) {
                Editing = true;
                Selected.ForEach( x => x.StartDragging() );
            }
            MoveSelected( x - key.DisplayX, y - key.DisplayY );
            return true;
        }

        private void MoveSelected( double diffX, double diffY ) {
            diffX = Math.Round( diffX );
            diffX = Math.Min( diffX, short.MaxValue - Selected.Max( x => x.DisplayX ) );
            diffX = Math.Max( diffX, -Selected.Min( x => x.DisplayX ) );
            foreach( var key in Selected ) {
                key.DisplayX += diffX;
                key.DisplayY += diffY;
            }
        }

        private void StopDragging() {
            Editing = false;
            var commands = new List<ICommand>();
            Selected.ForEach( x => x.StopDragging( commands ) );
            CommandManager.Add( new CompoundCommand( commands, OnUpdate ) );
        }

        private void SingleSelect() {
            var mousePos = ImGui.GetMousePos();
            AvfxCurveKey? closest = null;
            var closestDistance = ( float )Plugin.Configuration.CurveEditorGrabbingDistance;
            foreach( var key in AssignedCurves.SelectMany( x => x.Keys ) ) {
                var distance = ( ImPlot.PlotToPixels( key.Point ) - mousePos ).Length();
                if( distance >= closestDistance ) continue;
                closestDistance = distance;
                closest = key;
            }

            if( !ImGui.GetIO().KeyShift ) Selected.Clear();
            if( closest != null && !Selected.Contains( closest ) ) Selected.Add( closest );
        }

        public int SelectedCount => Selected.Count;

        public void Select( AvfxCurveKey key ) {
            Selected.Clear();
            Selected.Add( key );
        }

        public void DeleteSelected() {
            if( Selected.Count == 0 ) return;
            var commands = new List<ICommand>();
            foreach( var key in Selected ) commands.Add( new ListRemoveCommand<AvfxCurveKey>( key.Curve.Keys, key ) );
            Selected.Clear();
            CommandManager.Add( new CompoundCommand( commands, OnUpdate ) );
        }

        private void NewPoint() {
            var point = ImPlot.GetPlotMousePos();
            if( !AssignedCurves.Any() ) return;
            if( AssignedCurves.Count() == 1 ) NewPoint( AssignedCurves.First(), point ); // only one possible curve
            else {
                var selectedCurves = Selected.Select( x => x.Curve ).Distinct(); // add to currently selected curve
                if( selectedCurves.Count() == 1 && AssignedCurves.All( x => x.Keys.Count > 0 ) ) NewPoint( selectedCurves.First(), point );
                else { // need to create popup to pick
                    SavedPoint = point;
                    ImGui.OpenPopup( "NewPointPopup" );
                }
            }
        }

        private void NewPoint( AvfxCurveData curve, ImPlotPoint point ) {
            var time = ( int )Math.Clamp( Math.Round( point.X ), 0, short.MaxValue );
            var newKey = new AvfxCurveKey( curve, KeyType.Linear, time, 1, 1, IsColor ? 1.0f : ( float )curve.ToRadians( point.Y ) );
            CommandManager.Add( new ListAddCommand<AvfxCurveKey>( curve.Keys, newKey, curve.GetInsertIdx( time ), ( _, _ ) => OnUpdate() ) );
            Select( newKey );
        }

        public void OnUpdate() {
            foreach( var curve in Curves.Where( x => x.IsAssigned() ) ) curve.Cleanup();
            UpdateRender();
        }

        private void DrawGradient() {
            if( !IsColor || ColorCurve!.Keys.Count < 2 ) return;

            Plugin.DirectXManager.GradientRenderer.UpdateTexture( RenderId, File.GradientInstance, UpdateRender );

            var topLeft = new ImPlotPoint { X = ColorCurve.Keys[0].DisplayX, Y = 1 };
            var bottomRight = new ImPlotPoint { X = ColorCurve.Keys[^1].DisplayX, Y = -1 };
            ImPlot.PlotImage( "##Gradient", new ImTextureID( File.GradientInstance.Output ), topLeft, bottomRight );
        }

        private void UpdateRender() {
            if( !IsColor || ColorCurve!.Keys.Count < 2 ) return;
            Plugin.DirectXManager.GradientRenderer.SetGradient( RenderId, File.GradientInstance, [
                [.. ColorCurve.Keys.Select( x => (x.Time.Value, x.Color))]
            ] );
        }

        private static Vector4 GetLineColor( AvfxCurveData curve, int curveIdx ) => curve.GetAvfxName() switch {
            "X" or "XR" or "SclR" or "RanR" => new( 1, 0, 0, 1 ),
            "Y" or "YR" or "SclG" or "RanG" => new( 0, 1, 0, 1 ),
            "Z" or "ZR" or "SclB" or "RanB" => new( 0, 0, 1, 1 ),
            "A" or "SclA" or "RanA" => new( 1, 1, 1, 1 ),
            _ => LineColors[curveIdx % LineColors.Length],
        };

        private static void PlotLine( string label, double[] xs, double[] ys, Vector4 color, float width, ImPlotItemFlags flags = ImPlotItemFlags.None ) {
            if( xs.Length == 0 ) return;
            ImPlot.SetNextLineStyle( color, width );
            ImPlot.PlotLine( label, ref xs[0], ref ys[0], xs.Length, ( ImPlotLineFlags )flags );
        }

        private static uint Invert( Vector3 color ) =>
            color.X * 0.299 + color.Y * 0.587 + color.Z * 0.114 > 0.73 ? ImGui.GetColorU32( new Vector4( 0, 0, 0, 1 ) ) : ImGui.GetColorU32( new Vector4( 1, 1, 1, 1 ) );

        private static bool IsHovering() {
            var mousePos = ImGui.GetMousePos();
            var topLeft = ImPlot.GetPlotPos();
            var plotSize = ImPlot.GetPlotSize();
            if( mousePos.X >= topLeft.X && mousePos.X < topLeft.X + plotSize.X && mousePos.Y >= topLeft.Y && mousePos.Y < topLeft.Y + plotSize.Y ) return true;
            return false;
        }

        private void Copy() => LineEditorClipboard.Copy( AssignedCurves, IsColor );

        private void Paste() => PerformOnCopiedKeys( ( commands, keys, curve ) => {
            foreach( var key in keys ) {
                var newKey = new AvfxCurveKey( curve, key );
                commands.Add( new ListAddCommand<AvfxCurveKey>( curve.Keys, newKey, curve.GetInsertIdx( newKey.Time.Value ) ) );
            }
        } );

        private void Replace() => PerformOnCopiedKeys( ( commands, keys, curve ) => {
            commands.Add( new ListSetCommand<AvfxCurveKey>( curve.Keys, keys.Select( x => new AvfxCurveKey( curve, x ) ) ) );
        } );

        private void PerformOnCopiedKeys( Action<List<ICommand>, List<(KeyType, Vector4)>, AvfxCurveData> action ) {
            var commands = new List<ICommand>();
            foreach( var (curve, keys) in LineEditorClipboard.GetMatches( [.. AssignedCurves], IsColor ) ) action( commands, keys, curve );
            if( commands.Count > 0 ) CommandManager.Add( new CompoundCommand( commands, OnUpdate ) );
        }

        private void Clear() {
            CommandManager.Add( new CompoundCommand( AssignedCurves.Select( curve => new ListSetCommand<AvfxCurveKey>( curve.Keys, [] ) ), OnUpdate ) );
        }
    }
}