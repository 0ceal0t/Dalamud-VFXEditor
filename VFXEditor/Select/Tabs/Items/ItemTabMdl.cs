using System.Collections.Generic;
using System.Linq;

namespace VfxEditor.Select.Tabs.Items {
    public class SelectedMdl {
        public bool IsWeapon;
        public string WeaponPath;
        public List<SelectPath> ArmorPaths;
    }

    public class ItemTabMdl : ItemTab<SelectedMdl> {
        public ItemTabMdl( SelectDialog dialog, string name ) : base( dialog, name, "Item-Mdl", ItemTabFilter.Weapon | ItemTabFilter.SubWeapon | ItemTabFilter.Armor | ItemTabFilter.Accessory | ItemTabFilter.Glasses ) { }

        // ===== LOADING =====

        public override void LoadSelection( ItemRow item, out SelectedMdl loaded ) {
            loaded = new() {
                IsWeapon = false,
                WeaponPath = "",
                ArmorPaths = [],
            };

            if( item is ItemRowWeapon weapon ) {
                loaded = new() {
                    IsWeapon = true,
                    WeaponPath = weapon.MdlPath
                };
            }
            else if( item is ItemRowArmor armor ) {
                loaded = new() {
                    IsWeapon = false,
                    ArmorPaths = SelectDataUtils.FileExistsFilter( SelectDataUtils.CharacterRaces.Select( x => new SelectPath( x.Name, armor.GetMdlPath( x.Id ) ) ) )
                };

                // Weird case
                if( armor.Type == ItemType.RFinger ) {
                    loaded.ArmorPaths = [.. loaded.ArmorPaths.SelectMany( x => SelectDataUtils.FileExistsFilter( [
                        new( $"{x.Label} (Right)", x.Path ),
                        new( $"{x.Label} (Left)", x.Path.Replace( "_rir", "_ril" ) )
                    ] ) )];
                }
            }
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            if( Loaded.IsWeapon ) {
                Dialog.DrawPath( Loaded.WeaponPath, Selected.Name, SelectResultType.GameItem );
            }
            else {
                Dialog.DrawPaths( Loaded.ArmorPaths, Selected.Name, SelectResultType.GameItem );
            }
        }
    }
}