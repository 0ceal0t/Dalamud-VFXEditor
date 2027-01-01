using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using FFXIVClientStructs.FFXIV.Client.System.Resource;
using FFXIVClientStructs.FFXIV.Client.System.Resource.Handle;
using FFXIVClientStructs.Interop;
using FFXIVClientStructs.STD;
using System;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Ui.Tools.Files;

namespace VfxEditor.Ui.Tools.Resources {
    // Adapted from https://github.com/xivdev/Penumbra/blob/7e7e74a5346857328ee161d571c1f1ead6524e9a/Penumbra/UI/MenuTabs/TabResourceManager.cs
    public unsafe class ResourceTab : ToolFileTab<List<ResourceItem>> {
        private static readonly ResourceCategory[] Categories = Enum.GetValues<ResourceCategory>();

        protected override void DrawFiles() {
            var manager = ResourceManager.Instance();
            if( manager == null || manager->ResourceGraph == null ) return;

            foreach( var category in Categories ) {
                if( category == ResourceCategory.MaxCount ) continue;

                var maps = manager->ResourceGraph->GetContainer( category ).CategoryMaps;
                for( var idx = 0; idx < maps.Length; idx++ ) DrawCategory( category, idx, maps[idx].Value );
            }
        }

        private void DrawCategory( ResourceCategory category, int idx, StdMap<uint, Pointer<StdMap<uint, Pointer<ResourceHandle>>>>* types ) {
            if( types == null || ( idx > 0 && types->Count == 0 ) ) return;

            var suffix = idx == 0 ? "" : $" (Ex {idx})";
            using var tree = ImRaii.TreeNode( $"({( uint )category:D2}) {category}{suffix} - {types->Count}###{category}{idx}" );
            if( !tree ) return;

            foreach( var type in types->Keys ) DrawType( type, types->GetValueOrDefault( type ).Value );
        }

        private void DrawType( uint type, StdMap<uint, Pointer<ResourceHandle>>* resources ) {
            if( resources == null ) return;

            List<ResourceItem> items = null;
            if( Filtered ) {
                items = [.. GetItems( resources ).Where( x => x.File.Matches( Search ) )];
                if( items.Count == 0 ) return;
            }

            using var tree = ImRaii.TreeNode( $"({type:X8}) {GetTypeName( type )} - {resources->Count}###{type}" );
            if( tree ) DrawTable( items ?? GetItems( resources ) );
        }

        private List<ResourceItem> GetItems( StdMap<uint, Pointer<ResourceHandle>>* resources ) => GetCached( ( nint )resources, () => {
            var items = new List<ResourceItem>();
            foreach( var hash in resources->Keys ) {
                var resource = resources->GetValueOrDefault( hash ).Value;
                if( ToolFile.TryGet( resource, out var file ) ) items.Add( new( file, hash, ( nint )resource, resource->RefCount ) );
            }
            return items;
        } );

        private static void DrawTable( List<ResourceItem> items ) {
            using var table = ImRaii.Table( "Table", 4, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg | ImGuiTableFlags.NoSavedSettings );
            if( !table ) return;

            ImGui.TableSetupColumn( "Hash", ImGuiTableColumnFlags.WidthFixed, 80 * ImGuiHelpers.GlobalScale );
            ImGui.TableSetupColumn( "Ptr", ImGuiTableColumnFlags.WidthFixed, 100 * ImGuiHelpers.GlobalScale );
            ImGui.TableSetupColumn( "Refs", ImGuiTableColumnFlags.WidthFixed, 40 * ImGuiHelpers.GlobalScale );
            ImGui.TableSetupColumn( "Path", ImGuiTableColumnFlags.WidthStretch );
            ImGui.TableHeadersRow();

            // There can be thousands of files, so only draw the visible ones
            var clipper = ImGui.ImGuiListClipper();
            clipper.Begin( items.Count );
            while( clipper.Step() ) {
                for( var idx = clipper.DisplayStart; idx < clipper.DisplayEnd; idx++ ) DrawItem( items[idx] );
            }
            clipper.End();
            clipper.Destroy();
        }

        private static void DrawItem( ResourceItem item ) {
            using var _ = ImRaii.PushId( $"{item.Hash}" );

            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            ImGui.Text( $"0x{item.Hash:X8}" );

            ImGui.TableNextColumn();
            var address = $"0x{item.Address:X}";
            ImGui.Text( address );
            if( ImGui.IsItemClicked() ) ImGui.SetClipboardText( address );

            ImGui.TableNextColumn();
            ImGui.Text( $"{item.Refs}" );

            ImGui.TableNextColumn();
            item.File.DrawOpen();
            ImGui.SameLine();
            item.File.DrawPath();
        }

        private static string GetTypeName( uint type ) =>
            string.Concat( new[] { 24, 16, 8, 0 }.Select( x => ( char )( ( type >> x ) & 0xFF ) ).Where( x => x != 0 ) );
    }
}