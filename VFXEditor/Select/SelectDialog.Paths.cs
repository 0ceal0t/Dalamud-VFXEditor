using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Select.Tabs.BgmQuest;
using VfxEditor.Utils;

namespace VfxEditor.Select {
    public partial class SelectDialog {
        // ========= UTILS =========

        public void DrawBgmSituation( string name, BgmSituationStruct situation, SelectResultType resultType ) {
            if( situation.IsSituation ) {
                DrawPaths( [
                    new( "Day", situation.DayPath ),
                    new( "Night", situation.NightPath ),
                    new( "Battle", situation.BattlePath ),
                    new( "Daybreak", situation.DaybreakPath )
                ], name, resultType );
            }
            else DrawPath( situation.Path, name, resultType );
        }

        public static bool DrawIcon( uint iconId, Vector2 size ) {
            if( iconId <= 0 ) return false;
            var icon = Dalamud.TextureProvider.GetFromGameIcon( iconId ).GetWrapOrDefault();
            if( icon != null && icon.Handle != IntPtr.Zero ) {
                ImGui.Image( icon.Handle, size );
                if( ImGui.IsItemHovered() ) {
                    ImGui.BeginTooltip();
                    ImGui.Image( icon.Handle, icon.Size );
                    ImGui.EndTooltip();
                }

                return true;
            }
            return false;
        }

        // ========= HEADERS ========

        public void DrawPathGroups( IEnumerable<SelectPathGroup> groups, string resultName, SelectResultType resultType ) {
            foreach( var (label, paths, iconId) in groups ) {
                if( paths.Count == 0 ) continue;

                using var _ = ImRaii.PushId( label );

                var showIcon = DrawIcon( iconId, new( 40, 40 ) );
                if( showIcon ) {
                    using var spacing = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing );
                    ImGui.SameLine();
                }

                using var style = ImRaii.PushStyle( ImGuiStyleVar.FramePadding, ImGui.GetStyle().FramePadding with { Y = 12f }, showIcon );
                if( ImGui.CollapsingHeader( label, ImGuiTreeNodeFlags.DefaultOpen ) ) {
                    style.Dispose();
                    DrawPaths( paths, resultName, resultType );
                }
            }
        }

        // ========= TABLE ================

        public void DrawPath( string path, string resultName, SelectResultType resultType ) => DrawPaths( [new( null, path )], resultName, resultType );

        public void DrawPaths( IReadOnlyCollection<SelectPath> paths, string resultName, SelectResultType resultType ) {
            if( paths.Count == 0 ) return;

            using var _ = ImRaii.PushId( resultName );
            using var style = ImRaii.PushStyle( ImGuiStyleVar.CellPadding, new Vector2( 4, 4 ) );
            using var padding = ImRaii.PushStyle( ImGuiStyleVar.WindowPadding, new Vector2( 0, 0 ) );
            using var table = ImRaii.Table( "Table", 5,
                ImGuiTableFlags.RowBg | ImGuiTableFlags.NoHostExtendX | ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.PadOuterX | ImGuiTableFlags.Hideable | ImGuiTableFlags.NoSavedSettings );
            if( !table ) return;
            padding.Dispose();

            ImGui.TableSetupColumn( "##Icon", ImGuiTableColumnFlags.None );
            ImGui.TableSetupColumn( "##FavoriteName", ImGuiTableColumnFlags.None );
            ImGui.TableSetupColumn( "##Path", ImGuiTableColumnFlags.WidthStretch );
            ImGui.TableSetupColumn( "##Controls", ImGuiTableColumnFlags.None );
            ImGui.TableSetupColumn( "##Play", ImGuiTableColumnFlags.None );

            ImGui.TableSetColumnEnabled( 0, paths.Any( x => x.Icon > 0 ) ); // show icon?
            ImGui.TableSetColumnEnabled( 4, CanPlay && resultType != SelectResultType.Local ); // show play button?

            foreach( var ((label, path, iconId), idx) in paths.WithIndex() ) {
                using var __ = ImRaii.PushId( idx );
                DrawPathRow(
                    iconId,
                    label,
                    path,
                    string.IsNullOrEmpty( label ) ? resultName : ( label.StartsWith( '#' ) ? $"{resultName} {label}" : $"{resultName} ({label})" ),
                    resultType
                );
            }
        }

        private void DrawPathRow( uint iconId, string label, string path, string resultName, SelectResultType resultType ) {
            if( string.IsNullOrEmpty( path ) || path.Contains( "BGM_Null" ) ) return;

            var displayPath = path;
            if( path.Contains( '|' ) ) {
                var split = path.Split( "|" );
                displayPath = split[0];
                path = split[1];
            }
            var result = SelectResult.FromItem( resultType, resultName, path );

            ImGui.TableNextRow();

            ImGui.TableNextColumn(); // Icon
            DrawIcon( iconId, new( 40, 40 ) );

            ImGui.TableNextColumn(); // Favorite + name
            DrawFavorite( result );
            if( !string.IsNullOrEmpty( label ) ) {
                ImGui.SameLine();
                ImGui.Text( label );
            }

            using var style = ImRaii.PushStyle( ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemInnerSpacing );

            ImGui.TableNextColumn(); // Path
            if( displayPath.Contains( "/action.pap" ) ) {
                SelectUiUtils.DisplayPathWarning( displayPath, "Be careful about modifying this file, as it contains dozens of animations for every job" );
            }
            else SelectUiUtils.DisplayPath( displayPath );

            using var font = ImRaii.PushFont( UiBuilder.IconFont );

            ImGui.TableNextColumn(); // Controls
            if( ImGui.Button( FontAwesomeIcon.Check.ToIconString() ) ) Invoke( result );
            UiUtils.Tooltip( "Select this file" );
            if( HasAddAction ) {
                ImGui.SameLine();
                if( ImGui.Button( FontAwesomeIcon.Plus.ToIconString() ) ) InvokeAddAction( result );
                UiUtils.Tooltip( "Open as new document" );
            }

            ImGui.TableNextColumn(); // Play
            if( CanPlay && resultType != SelectResultType.Local ) PlayButton( path );
        }
    }
}