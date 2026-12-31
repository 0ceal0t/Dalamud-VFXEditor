using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using VfxEditor.Utils;

namespace VfxEditor.Select {
    public class SelectUiUtils {
        public static SelectResult GetSelectResult( string path, SelectResultType resultType, string resultName ) {
            var resultPrefix = resultType.ToString().ToUpperInvariant().Replace( "GAME", "" );
            return new SelectResult( resultType, resultName, $"[{resultPrefix}] {resultName}", path );
        }

        public static void DisplayNoVfx() {
            using( var style = ImRaii.PushColor( ImGuiCol.Text, UiUtils.YELLOW_ACCENT ) ) {
                ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 5 );
                ImGui.TextWrapped( $"This item does not have a VFX. See the link below for information on adding one" );
            }
            UiUtils.WikiButton( "https://github.com/0ceal0t/Dalamud-VFXEditor/wiki/Adding-a-VFX-to-an-Item-Without-One" );
        }

        public static bool Matches( string item, string query ) => item.Contains( query, StringComparison.CurrentCultureIgnoreCase );

        public static void DisplayPath( string path ) {
            using( var disabled = ImRaii.Disabled() ) {
                ImGui.TextWrapped( path );
            }
            if( ImGui.IsItemClicked() ) ImGui.SetClipboardText( path );
            UiUtils.Tooltip( "Click to copy path" );
        }

        public static void DisplayPathWarning( string path, string warning ) {
            using( var style = ImRaii.PushColor( ImGuiCol.Text, UiUtils.YELLOW_ACCENT ) ) {
                ImGui.TextWrapped( path );
            }
            UiUtils.Tooltip( warning );
        }

        public static void DisplayVisible( int count, float itemHeight, out int preItems, out int showItems, out int postItems ) {
            preItems = ( int )Math.Floor( ImGui.GetScrollY() / itemHeight );
            showItems = ( int )Math.Ceiling( ( ImGui.GetWindowSize().Y - ImGui.GetCursorPosY() ) / itemHeight );
            postItems = count - showItems - preItems;
        }

        public static void NpcThankYou() {
            ImGui.TextDisabled( "Npc file list provided by ResLogger" );
            ImGui.SameLine();
            if( ImGui.SmallButton( "Github##ResLogger" ) ) UiUtils.OpenUrl( "https://github.com/lmcintyre/ResLogger2" );
        }
    }
}