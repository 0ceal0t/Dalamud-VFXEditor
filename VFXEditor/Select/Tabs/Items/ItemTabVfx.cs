using Dalamud.Bindings.ImGui;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Interop.Penumbra;

namespace VfxEditor.Select.Tabs.Items {
    public class SelectedVfx {
        public string ImcPath;
        public List<string> Paths;
    }

    public class ItemTabVfx : ItemTab<SelectedVfx> {
        public ItemTabVfx( SelectDialog dialog, string name ) : this( dialog, name, "Item-Vfx", ItemTabFilter.Weapon | ItemTabFilter.SubWeapon | ItemTabFilter.Armor ) { }

        public ItemTabVfx( SelectDialog dialog, string name, string state, ItemTabFilter filter ) : base( dialog, name, state, filter ) { }

        // ===== LOADING =====

        public override void LoadSelection( ItemRow item, out SelectedVfx loaded ) {
            loaded = null;
            if( !SelectDataUtils.TryGetImcIds( item.ImcPath, item.Variant, x => x.VfxId, out var ids ) ) return;

            var manipulations = Plugin.PenumbraIpc.GetPlayerImcEntries();
            foreach( var (identifier, entry) in manipulations ) {
                if( identifier.PrimaryId == item.Ids.Id && identifier.Variant == item.Variant && $"{item.Type}" == $"{identifier.EquipSlot}" ) ids.Add( entry.VfxId );
            }

            loaded = new() {
                ImcPath = item.ImcPath,
                Paths = [.. ids.Select( item.GetVfxPath )]
            };
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            ImGui.Text( $"Variant: {Selected.Variant}" );
            SelectUiUtils.DisplaySourcePath( "IMC", Loaded.ImcPath );

            Dialog.DrawPaths( SelectPath.Indexed( Loaded.Paths ), Selected.Name, SelectResultType.GameItem );

            if( Loaded.Paths.Count == 0 ) SelectUiUtils.DisplayNoVfx();
        }
    }
}