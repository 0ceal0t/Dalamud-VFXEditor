using System.Collections.Generic;

namespace VfxEditor.Select.Tabs.Items {
    public class ItemTabPap : ItemTab<List<SelectPath>> {
        public ItemTabPap( SelectDialog dialog, string name ) : base( dialog, name, "Item-Pap", ItemTabFilter.Weapon ) { }

        // ===== LOADING =====

        public override void LoadSelection( ItemRow item, out List<SelectPath> loaded ) {
            loaded = [];

            // Motion animation
            if( item is not ItemRowWeapon weapon ) return;
            if( Dalamud.DataManager.FileExists( weapon.PapPath ) ) loaded.Add( new( "Motion", weapon.PapPath ) );

            // Material animation
            if( !SelectDataUtils.TryGetImcIds( item.ImcPath, item.Variant, x => x.MaterialAnimationId, out var ids ) ) return;
            foreach( var id in ids ) loaded.Add( new( $"Material {id}", weapon.GetMaterialPap( id ) ) );
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            Dialog.DrawPaths( Loaded, Selected.Name, SelectResultType.GameItem );
        }
    }
}