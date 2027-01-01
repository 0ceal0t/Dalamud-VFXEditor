using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Character {
    public class SelectedMtrl {
        public List<SelectPathGroup> Faces;
        public List<SelectPathGroup> Bodies;
        public List<SelectPathGroup> Hairs;
        public List<SelectPathGroup> Ears;
        public List<SelectPathGroup> Tails;
    }

    public class CharacterTabMtrl : SelectItemTab<CharacterRow, SelectedMtrl> {
        public CharacterTabMtrl( SelectDialog dialog, string name ) : base( dialog, name, "Character" ) { }

        // ===== LOADING =====

        public override void LoadData() => CharacterTab.Load( Items );

        public override void LoadSelection( CharacterRow item, out SelectedMtrl loaded ) {
            loaded = new() {
                Faces = GetPart( "Face", CharacterPart.Face, item, item.Data.FaceOptions, ["fac_a", "fac_b", "fac_c", "etc_a", "etc_b", "etc_c", "iri_a", "etc_d", "acc_b"], item.Data.FaceToIcon ),
                Bodies = GetPart( "Body", CharacterPart.Body, item, item.Data.BodyOptions, ["a"], variants: 5 ),
                Hairs = GetPart( "Hair", CharacterPart.Hair, item, item.Data.HairOptions, ["hir_a", "acc_b"], item.Data.HairToIcon ),
                Ears = GetPart( "Ear", CharacterPart.Ear, item, item.Data.EarOptions, ["fac_a", "a"], item.Data.FeatureToIcon ),
                Tails = GetPart( "Tail", CharacterPart.Tail, item, item.Data.TailOptions, ["a"], item.Data.FeatureToIcon, variants: 5 )
            };
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            using var tabBar = ImRaii.TabBar( "Tabs" );
            if( !tabBar ) return;

            if( ImGui.BeginTabItem( "Faces" ) ) {
                Dialog.DrawPathGroups( Loaded.Faces, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Bodies" ) ) {
                Dialog.DrawPathGroups( Loaded.Bodies, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Hairs" ) ) {
                Dialog.DrawPathGroups( Loaded.Hairs, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Ears" ) ) {
                Dialog.DrawPathGroups( Loaded.Ears, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Tails" ) ) {
                Dialog.DrawPathGroups( Loaded.Tails, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
        }

        private static List<SelectPathGroup> GetPart( string name, CharacterPart part, CharacterRow item, IEnumerable<int> ids, IEnumerable<string> suffixes, Dictionary<int, uint> iconMap = null, int variants = 1 ) =>
            [.. ids
            .Select( id => new SelectPathGroup(
                $"{name} {id}",
                SelectPath.Indexed( Enumerable.Range( 1, variants )
                    .SelectMany( variant => suffixes.Select( suffix => item.GetMtrl( part, id, suffix, variant ) ) )
                    .Where( Dalamud.DataManager.FileExists ) ),
                iconMap?.GetValueOrDefault( id ) ?? 0
            ) )
            .Where( x => x.Paths.Count > 0 )];
    }
}