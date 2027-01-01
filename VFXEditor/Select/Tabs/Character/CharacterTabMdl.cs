using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Character {
    public class SelectedMdl {
        public List<SelectPath> Faces;
        public List<SelectPath> Bodies;
        public List<SelectPath> Hairs;
        public List<SelectPath> Ears;
        public List<SelectPath> Tails;
    }

    public class CharacterTabMdl : SelectItemTab<CharacterRow, SelectedMdl> {
        public CharacterTabMdl( SelectDialog dialog, string name ) : base( dialog, name, "Character" ) { }

        // ===== LOADING =====

        public override void LoadData() => CharacterTab.Load( Items );

        public override void LoadSelection( CharacterRow item, out SelectedMdl loaded ) {
            loaded = new() {
                Faces = GetPart( "Face", CharacterPart.Face, item, item.Data.FaceOptions, item.Data.FaceToIcon ),
                Bodies = SelectDataUtils.FileExistsFilter( item.Data.BodyOptions.SelectMany( id => new List<SelectPath> {
                    new( $"Body {id}", item.GetMdl( CharacterPart.Body, id ) ),
                    new( $"Body {id} Hands", item.GetMdl( CharacterPart.Body, id, "glv" ) ),
                    new( $"Body {id} Legs", item.GetMdl( CharacterPart.Body, id, "dwn" ) ),
                    new( $"Body {id} Feet", item.GetMdl( CharacterPart.Body, id, "sho" ) )
                } ) ),
                Hairs = GetPart( "Hair", CharacterPart.Hair, item, item.Data.HairOptions, item.Data.HairToIcon ),
                Ears = GetPart( "Ear", CharacterPart.Ear, item, item.Data.EarOptions, item.Data.FeatureToIcon ),
                Tails = GetPart( "Tail", CharacterPart.Tail, item, item.Data.TailOptions, item.Data.FeatureToIcon )
            };
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            using var tabBar = ImRaii.TabBar( "Tabs" );
            if( !tabBar ) return;

            if( ImGui.BeginTabItem( "Faces" ) ) {
                Dialog.DrawPaths( Loaded.Faces, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Bodies" ) ) {
                Dialog.DrawPaths( Loaded.Bodies, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Hairs" ) ) {
                Dialog.DrawPaths( Loaded.Hairs, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Ears" ) ) {
                Dialog.DrawPaths( Loaded.Ears, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Tails" ) ) {
                Dialog.DrawPaths( Loaded.Tails, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
        }

        private static List<SelectPath> GetPart( string name, CharacterPart part, CharacterRow item, IEnumerable<int> ids, Dictionary<int, uint> iconMap ) =>
            SelectDataUtils.FileExistsFilter( ids.Select( id => new SelectPath( $"{name} {id}", item.GetMdl( part, id ), iconMap.GetValueOrDefault( id ) ) ) );
    }
}