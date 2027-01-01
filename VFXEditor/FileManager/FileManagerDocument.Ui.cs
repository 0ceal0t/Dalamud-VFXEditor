using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Numerics;
using VfxEditor.Interop.Penumbra;
using VfxEditor.Select;
using VfxEditor.Utils;

namespace VfxEditor.FileManager {
    public abstract partial class FileManagerDocument<TFile> {
        public void Draw() {
            if( Plugin.Configuration.WriteLocationError ) {
                ImGui.TextWrapped( $"VFXEditor does not have access to {Plugin.Configuration.WriteLocation}. Please go to [File > Settings] and change it, then restart your game" );
                return;
            }

            // A negative width would make the column end before it starts, which ImGui doesn't allow
            var searchWidth = Math.Max( ImGui.GetContentRegionAvail().X - 20 - 125, 1 );

            using( var style = ImRaii.PushStyle( ImGuiStyleVar.WindowPadding, new Vector2( 0 ) ) )
            using( var _ = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( 0 ) ) ) {
                ImGui.Columns( 3, "Columns", false );
                ImGui.SetColumnWidth( 0, 20 );
            }
            DrawArrowColumn();

            using( var _ = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( 0 ) ) ) {
                ImGui.NextColumn();
                ImGui.SetColumnWidth( 1, searchWidth );
            }
            DrawSearchBarsColumn();

            using( var _ = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( 0 ) ) ) {
                ImGui.NextColumn();
                ImGui.SetColumnWidth( 2, 126 );
            }
            DrawExtraColumn();

            ImGui.Columns( 1 );

            DrawBody();
        }

        protected virtual void DrawArrowColumn() {
            var pos = ImGui.GetCursorScreenPos() + new Vector2( 5, 0 );
            var height = ImGui.GetFrameHeight();
            var spacing = ImGui.GetStyle().ItemSpacing.Y;

            var radius = 5f;
            var width = 15f;
            var segmentResolution = 10;
            var thickness = 2;

            var arrowHeight = 8;
            var arrowWidth = 8;

            var drawList = ImGui.GetWindowDrawList();
            var topLeft = pos + new Vector2( 0, height * 0.5f );
            var topRight = topLeft + new Vector2( width, 0 );
            var bottomRight = pos + new Vector2( width, height * 1.5f + spacing - 1 );
            var bottomLeft = new Vector2( topLeft.X, bottomRight.Y );

            var hovered = ImGui.IsWindowFocused( ImGuiFocusedFlags.RootWindow ) && ImGui.IsMouseHoveringRect( topLeft - new Vector2( 5, 5 ), bottomRight + new Vector2( 5, 5 ) );

            var color = hovered ?
                ImGui.ColorConvertFloat4ToU32( UiUtils.YELLOW_ACCENT ) :
                ( Disabled ?
                    ImGui.ColorConvertFloat4ToU32( UiUtils.RED_COLOR ) :
                    ImGui.GetColorU32( ImGuiCol.TextDisabled )
               );

            if( hovered && ImGui.IsMouseClicked( ImGuiMouseButton.Left ) ) {
                Disabled = !Disabled;
                PenumbraTempMod.MarkDirty();
            }

            var topLeftCurveCenter = new Vector2( topLeft.X + radius, topLeft.Y + radius );
            var bottomLeftCurveCenter = new Vector2( bottomLeft.X + radius, bottomLeft.Y - radius );

            drawList.PathArcTo( topLeftCurveCenter, radius, DegreesToRadians( 180 ), DegreesToRadians( 270 ), segmentResolution );
            drawList.PathStroke( color, ImDrawFlags.None, thickness );

            drawList.PathArcTo( bottomLeftCurveCenter, radius, DegreesToRadians( 90 ), DegreesToRadians( 180 ), segmentResolution );
            drawList.PathStroke( color, ImDrawFlags.None, thickness );

            drawList.AddLine( topLeft + new Vector2( -0.5f, radius - 0.5f ), bottomLeft + new Vector2( -0.5f, -radius + 0.5f ), color, thickness );
            drawList.AddLine( topLeft + new Vector2( radius - 0.5f, -0.5f ), topRight + new Vector2( 0, -0.5f ), color, thickness );
            drawList.AddLine( bottomLeft + new Vector2( radius - 0.5f, -0.5f ), bottomRight + new Vector2( -4, -0.5f ), color, thickness );

            if( Disabled ) {
                var crossCenter = ( topLeft + ( bottomLeft - topLeft ) / 2 ) + new Vector2( -0.5f, 0f );
                var crossHeight = arrowHeight / 2;

                drawList.AddLine( crossCenter + new Vector2( crossHeight, crossHeight ), crossCenter + new Vector2( -crossHeight, -crossHeight ), color, thickness );
                drawList.AddLine( crossCenter + new Vector2( -crossHeight, crossHeight ), crossCenter + new Vector2( crossHeight, -crossHeight ), color, thickness );
            }
            else {
                drawList.AddTriangleFilled( bottomRight, bottomRight + new Vector2( -arrowWidth, arrowHeight / 2 ), bottomRight + new Vector2( -arrowWidth, -arrowHeight / 2 ), color );
            }

            if( hovered ) UiUtils.Tooltip( "Toggle replacement", true );
        }

        private static float DegreesToRadians( float degrees ) => MathF.PI / 180 * degrees;

        protected void DrawSearchBarsColumn() {
            var timesWidth = UiUtils.GetPaddedIconSize( FontAwesomeIcon.Times );
            var searchWidth = UiUtils.GetPaddedIconSize( FontAwesomeIcon.Search );
            // 3 * 2 for spacing, 25 for some more padding
            var inputWidth = Math.Min( 550, ImGui.GetColumnWidth() - timesWidth - searchWidth - ( 3 * 2 ) - 20 );

            DisplaySourceBar( inputWidth );
            DisplayReplaceBar( inputWidth );
        }

        protected virtual void DrawExtraColumn() { }

        // ====== TEXT INPUTS ============

        protected void DisplaySourceBar( float inputSize ) {
            using var _ = ImRaii.PushId( "Source" );
            using var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( 3, 4 ) );

            if( LocalSource ) {
                var reloadWidth = UiUtils.GetIconSize( FontAwesomeIcon.Sync ).X;
                var replaceWidth = UiUtils.GetIconSize( FontAwesomeIcon.Upload ).X;
                inputSize -= ( reloadWidth + replaceWidth + ( ImGui.GetStyle().FramePadding.X * 4 ) + 6 );
            }

            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                if( ImGui.Button( FontAwesomeIcon.Search.ToIconString() ) ) Window.ShowSource();
            }

            // A source is only set once it has loaded successfully, so it is always valid
            if( DrawBar( inputSize, Source == null ? "SELECT A FILE TO USE" : SourceDisplay, ref SourceTextInput, Source, GamePathStatus.Valid, null, Window.SourceSelect.Focused, out var result ) ) {
                SetSource( result );
            }

            // Local files
            if( LocalSource ) {
                using var font = ImRaii.PushFont( UiBuilder.IconFont );
                ImGui.SameLine();
                if( ImGui.Button( FontAwesomeIcon.Sync.ToIconString() ) ) {
                    if( SetSource( Source, addRecent: false ) ) Dalamud.OkNotification( "Reloaded " + Source.Path );
                }
                UiUtils.Tooltip( "Reload the source file from disk" );
                ImGui.SameLine();
                if( ImGui.Button( FontAwesomeIcon.Upload.ToIconString() ) && File != null ) {
                    System.IO.File.WriteAllBytes( Source.Path, File.ToBytes() );
                    Dalamud.OkNotification( "Exported to " + Source.Path );
                }
                UiUtils.Tooltip( "Overwrite the source file on disk with your changes" );
            }

            ImGui.SameLine();
            using( ImRaii.Disabled( Source == null ) ) {
                using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                    if( UiUtils.TransparentButton( FontAwesomeIcon.Times.ToIconString(), UiUtils.RED_COLOR ) ) RemoveSource();
                }
                UiUtils.Tooltip( "Clear", ImGui.IsItemHovered() );
            }
        }

        protected void DisplayReplaceBar( float inputSize ) {
            using var _ = ImRaii.PushId( "Replace" );
            using var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( 3, 4 ) );

            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                if( ImGui.Button( FontAwesomeIcon.Search.ToIconString() ) ) Window.ShowReplace();
            }

            var status = GamePathUtils.GetReplaceStatus( Replace, Extension, out var statusMessage );
            if( DrawBar( inputSize, Replace == null ? "SELECT A FILE TO REPLACE" : ReplaceDisplay, ref ReplaceTextInput, Replace, status, statusMessage, Window.ReplaceSelect.Focused, out var result ) ) {
                SetReplace( result );
            }

            ImGui.SameLine();
            using( ImRaii.Disabled( Replace == null ) ) {
                using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                    if( UiUtils.TransparentButton( FontAwesomeIcon.Times.ToIconString(), UiUtils.RED_COLOR ) ) RemoveReplace();
                }
                UiUtils.Tooltip( "Clear", ImGui.IsItemHovered() );
            }
        }

        private bool DrawBar( float inputSize, string display, ref string inputText, SelectResult selectResult, GamePathStatus status, string statusMessage, bool highlight, out SelectResult result ) {
            using var border = ImRaii.PushStyle( ImGuiStyleVar.FrameBorderSize, 2f, highlight );
            using var borderColor = ImRaii.PushColor( ImGuiCol.Border, UiUtils.YELLOW_ACCENT, highlight );

            var edited = false;
            result = null;

            ImGui.SameLine();
            ImGui.SetNextItemWidth( inputSize );
            // While typing the text is white, once a path is selected the hint is colored by whether it is valid
            using( var color = ImRaii.PushColor( ImGuiCol.TextDisabled, GamePathUtils.GetStatusColor( status ), selectResult != null ) ) {
                if( ImGui.InputTextWithHint( "", display, ref inputText, 255, ImGuiInputTextFlags.EnterReturnsTrue ) ) {
                    var cleanedPath = inputText.Trim().Replace( "\\", "/" );
                    result = SelectResult.FromGamePath( cleanedPath );
                    edited = true;
                }
            }
            if( selectResult != null && !string.IsNullOrEmpty( statusMessage ) && string.IsNullOrEmpty( inputText ) ) UiUtils.Tooltip( statusMessage );
            DrawCopy( selectResult );
            return edited;
        }

        private static void DrawCopy( SelectResult result ) {
            if( result == null ) return;
            if( ImGui.IsItemClicked( ImGuiMouseButton.Right ) ) ImGui.OpenPopup( "CopyPopup" );

            using var popup = ImRaii.Popup( "CopyPopup" );
            if( !popup ) return;
            ImGui.TextDisabled( result.Path );
            if( ImGui.IsItemClicked() ) ImGui.SetClipboardText( result.Path );
            UiUtils.Tooltip( "Click to copy path" );
        }

        // ==========================

        protected virtual void DrawControls() {
            using( ImRaii.PushStyle( ImGuiStyleVar.FramePadding, new Vector2( 20, ImGui.GetStyle().FramePadding.Y ) ) )
            using( ImRaii.PushColor( ImGuiCol.Button, UiUtils.ACCENT_COLOR ) ) {
                if( ImGui.Button( "UPDATE" ) ) Update();
            }
            UiUtils.Tooltip( "Update the game to reflect the changes you have made" );

            File.Command.DrawButtons();

            using( var spacing = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing ) ) {
                ImGui.SameLine();
            }
            using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                if( ImGui.Button( FontAwesomeIcon.Save.ToIconString() ) ) ImGui.OpenPopup( "SaveButtonPopup" );
            }
            UiUtils.Tooltip( "Export your changes" );

            using( var popup = ImRaii.Popup( "SaveButtonPopup" ) ) {
                if( popup ) {
                    if( ImGui.Selectable( "Penumbra mod" ) ) Plugin.PenumbraExportDialog.Show();
                    if( ImGui.Selectable( "TexTools mod" ) ) Plugin.TexToolsExportDialog.Show();
                    ImGui.Separator();
                    if( ImGui.Selectable( "Export just this file" ) ) ExportRawDialog();
                }
            }

            ImGui.SameLine();
            UiUtils.ShowVerifiedStatus( Verified );

            var warnings = GetWarningText();
            if( !string.IsNullOrEmpty( warnings ) ) {
                using var _ = ImRaii.PushColor( ImGuiCol.Text, UiUtils.RED_COLOR );
                ImGui.SameLine();
                using( var font = ImRaii.PushFont( UiBuilder.IconFont ) ) {
                    ImGui.Text( FontAwesomeIcon.ExclamationCircle.ToIconString() );
                }
                UiUtils.Tooltip( warnings );
            }
        }

        protected virtual float GetExtraControlsWidth() => 0;

        protected virtual void DrawExtraControls() { }

        protected virtual string GetWarningText() => "";

        protected virtual void DrawBody() {
            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 2 );
            ImGui.Separator();
            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 5 );

            if( File == null ) {
                DisplayBeginHelpText();
                return;
            }

            DrawControls();

            if( GetExtraControlsWidth() > 0 ) {
                var space = ImGui.GetContentRegionAvail();
                ImGui.SameLine( space.X - GetExtraControlsWidth() + ImGui.GetStyle().ItemSpacing.X );
                DrawExtraControls();
            }

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 5 );

            using var _ = ImRaii.PushId( "Body" );
            File.Draw();
        }

        public void DrawRename() {
            Name ??= "";
            using var _ = ImRaii.PushId( "Rename" );
            ImGui.InputTextWithHint( "", $"Rename: {ReplaceDisplay}", ref Name, 64, ImGuiInputTextFlags.AutoSelectAll );
        }

        // ========================

        protected static void DisplayBeginHelpText() {
            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 15 );

            var availWidth = ImGui.GetContentRegionMax().X;
            var width = Math.Min( availWidth, 500 );
            ImGui.SetCursorPosX( ImGui.GetCursorPosX() + ( availWidth - width ) / 2 );
            using var child = ImRaii.Child( "HelpTextChild", new Vector2( width, -1 ) );

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 30 );

            var buttonWidth = ImGui.GetContentRegionMax().X - ImGui.GetStyle().FramePadding.X * 2;

            ImGui.PushStyleColor( ImGuiCol.Button, new Vector4( 0.41764705882f, 0.41764705882f, 0.41764705882f, 1 ) );
            if( ImGui.Button( "Wiki + Guides", new Vector2( buttonWidth, 0 ) ) ) {
                UiUtils.OpenUrl( "https://github.com/0ceal0t/Dalamud-VFXEditor/wiki" );
            }
            ImGui.PopStyleColor();

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 2 );

            ImGui.PushStyleColor( ImGuiCol.Button, new Vector4( 0.21764705882f, 0.21764705882f, 0.21764705882f, 1 ) );
            if( ImGui.Button( "Github", new Vector2( buttonWidth, 0 ) ) ) {
                UiUtils.OpenUrl( "https://github.com/0ceal0t/Dalamud-VFXEditor" );
            }
            ImGui.PopStyleColor();

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 2 );

            ImGui.PushStyleColor( ImGuiCol.Button, new Vector4( 0.21764705882f, 0.21764705882f, 0.21764705882f, 1 ) );
            if( ImGui.Button( "Report an Issue", new Vector2( buttonWidth, 0 ) ) ) {
                UiUtils.OpenUrl( "https://github.com/0ceal0t/Dalamud-VFXEditor/issues" );
            }
            ImGui.PopStyleColor();

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 2 );

            ImGui.PushStyleColor( ImGuiCol.Button, new Vector4( 0.33725490196f, 0.38431372549f, 0.96470588235f, 1 ) );
            if( ImGui.Button( "XIVLauncher Discord", new Vector2( buttonWidth, 0 ) ) ) {
                UiUtils.OpenUrl( "https://discord.gg/3NMcUV5" );
            }
            ImGui.PopStyleColor();
        }

        private static readonly string WarningText = "DO NOT modify movement abilities (dashes, backflips). Please read a guide before attempting to modify a .tmb or .pap file";

        protected static void DrawAnimationWarning() {
            using var color = ImRaii.PushColor( ImGuiCol.Border, new Vector4( 1, 0, 0, 0.3f ) );
            color.Push( ImGuiCol.ChildBg, new Vector4( 1, 0, 0, 0.1f ) );

            var style = ImGui.GetStyle();
            var iconSize = UiUtils.GetIconSize( FontAwesomeIcon.Globe ) + 2 * style.FramePadding;
            var textWidth = Math.Max( ImGui.GetContentRegionAvail().X - ( 2 * style.WindowPadding.X ) - ( 2 * style.ItemSpacing.X ) - iconSize.X, 1 );
            var textSize = ImGui.CalcTextSize( WarningText, wrapWidth: textWidth );

            using var child = ImRaii.Child( "Warning", new Vector2( -1, Math.Max( textSize.Y, iconSize.Y ) + ( 2 * style.WindowPadding.Y ) ), true, ImGuiWindowFlags.NoScrollbar );
            using( var _ = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, new Vector2( 0 ) ) ) {
                ImGui.Columns( 2, "##WarningColumns", false );
                ImGui.SetColumnWidth( 0, textWidth );
            }

            using( var textColor = ImRaii.PushColor( ImGuiCol.Text, 0xFF4A67FF ) ) {
                ImGui.TextWrapped( WarningText );
            }

            ImGui.NextColumn();
            ImGui.SetColumnWidth( 1, iconSize.X + ( 2 * style.ItemSpacing.X ) );

            using var font = ImRaii.PushFont( UiBuilder.IconFont );
            if( ImGui.Button( FontAwesomeIcon.Globe.ToIconString() ) ) UiUtils.OpenUrl( "https://github.com/0ceal0t/Dalamud-VFXEditor/wiki" );

            ImGui.Columns( 1 );
        }
    }
}