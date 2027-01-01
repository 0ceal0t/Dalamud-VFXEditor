using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Character {
    public class SelectedSkeleton {
        public string BodyPath;
        public List<SelectPath> FacePaths;
        public List<SelectPath> HairPaths;
    }

    public class CharacterTabSkeleton : SelectItemTab<CharacterRow, SelectedSkeleton> {
        private readonly string Prefix;
        private readonly string Extension;
        private readonly bool HairFace;

        public CharacterTabSkeleton( SelectDialog dialog, string name, string prefix, string extension, bool hairFace ) : base( dialog, name, "Character" ) {
            Prefix = prefix;
            Extension = extension;
            HairFace = hairFace;
        }

        // ===== LOADING =====

        public override void LoadData() => CharacterTab.Load( Items );

        public override void LoadSelection( CharacterRow item, out SelectedSkeleton loaded ) {
            loaded = new() {
                BodyPath = $"chara/human/{item.SkeletonId}/skeleton/base/b0001/{Prefix}_{item.SkeletonId}b0001.{Extension}"
            };

            if( !HairFace ) return;

            loaded.FacePaths = item.Data.GetFaceSkeletonPaths( id => GetPath( item, "face", id ) );
            loaded.HairPaths = item.Data.GetHairSkeletonPaths( id => GetPath( item, "hair", id ) );
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            if( Dalamud.DataManager.FileExists( Loaded.BodyPath ) )
                Dialog.DrawPath( Loaded.BodyPath, $"{Selected.Name} Body", SelectResultType.GameCharacter );

            if( !HairFace ) return;

            ImGui.SetCursorPosY( ImGui.GetCursorPosY() + 3 );

            using var tabBar = ImRaii.TabBar( "Tabs" );
            if( !tabBar ) return;

            if( ImGui.BeginTabItem( "Hair" ) ) {
                Dialog.DrawPaths( Loaded.HairPaths, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }

            if( ImGui.BeginTabItem( "Face" ) ) {
                Dialog.DrawPaths( Loaded.FacePaths, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
        }

        private string GetPath( CharacterRow item, string part, int id ) =>
            $"chara/human/{item.SkeletonId}/skeleton/{part}/{part[0]}{id:D4}/{Prefix}_{item.SkeletonId}{part[0]}{id:D4}.{Extension}";
    }
}