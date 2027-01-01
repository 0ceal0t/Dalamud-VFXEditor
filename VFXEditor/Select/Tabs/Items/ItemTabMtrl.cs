using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Linq;

namespace VfxEditor.Select.Tabs.Items {
    public class SelectedMtrl {
        public bool IsWeapon;
        public List<SelectPath> WeaponPaths;
        public List<SelectPathGroup> ArmorPaths;
    }

    public class ItemTabMtrl : ItemTab<SelectedMtrl> {
        private static readonly string[] Suffixes = ["a", "b", "c", "d", "e"];

        public ItemTabMtrl( SelectDialog dialog, string name ) : base( dialog, name, "Item-Mtrl", ItemTabFilter.Weapon | ItemTabFilter.SubWeapon | ItemTabFilter.Armor | ItemTabFilter.Accessory | ItemTabFilter.Glasses ) { }

        // ===== LOADING =====

        public override void LoadSelection( ItemRow item, out SelectedMtrl loaded ) {
            loaded = new() {
                IsWeapon = false,
                WeaponPaths = [],
                ArmorPaths = [],
            };

            if( !SelectDataUtils.TryGetImcIds( item.ImcPath, item.Variant, x => x.MaterialId, out var ids, item.ImcPart ) || ids.Count == 0 ) return;
            var id = ids[0];

            if( item is ItemRowWeapon weapon ) {
                loaded = new() {
                    IsWeapon = true,
                    WeaponPaths = GetPaths( suffix => weapon.GetMtrlPath( id, suffix ) )
                };
            }
            else if( item is ItemRowArmor armor ) {
                loaded = new() {
                    IsWeapon = false,
                    ArmorPaths = [.. SelectDataUtils.CharacterRaces.Select( race =>
                        new SelectPathGroup( race.Name, GetPaths( suffix => armor.GetMtrlPath( id, race.Id, suffix ) ) ) )]
                };
            }
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            ImGui.Text( $"Variant: {Selected.Variant}" );

            if( string.IsNullOrEmpty( Selected.ImcPath ) ) return;
            SelectUiUtils.DisplaySourcePath( "IMC", Selected.ImcPath );

            if( Loaded.IsWeapon ) {
                Dialog.DrawPaths( Loaded.WeaponPaths, Selected.Name, SelectResultType.GameItem );
            }
            else {
                Dialog.DrawPathGroups( Loaded.ArmorPaths, Selected.Name, SelectResultType.GameItem );
            }
        }

        private static List<SelectPath> GetPaths( Func<string, string> getPath ) => [.. Suffixes
            .Select( x => new SelectPath( x.ToUpperInvariant(), getPath( x ) ) )
            .Where( x => Dalamud.GameFileExists( x.Path ) )];
    }
}