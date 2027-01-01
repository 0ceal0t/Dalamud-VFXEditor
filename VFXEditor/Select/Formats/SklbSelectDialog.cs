using VfxEditor.Formats.SklbFormat;
using VfxEditor.Select.Tabs.Character;
using VfxEditor.Select.Tabs.Skeleton;

namespace VfxEditor.Select.Formats {
    public class SklbSelectDialog : SelectDialog {
        public SklbSelectDialog( string id, SklbManagerWindow window, bool isSourceDialog ) : base( id, "sklb", window, isSourceDialog ) {
            GameTabs.AddRange( [
                new SkeletonTabArmor( this, "Armor", "skl", "sklb" ),
                new SkeletonTabWeapon( this, "Weapon", "skl", "sklb" ),
                new SkeletonTabNpc( this, "Npc" , "skl", "sklb"),
                new CharacterTabSkeleton( this, "Character", "skl", "sklb", true ),
                new SkeletonTabMount( this, "Mount", "skl", "sklb")
            ] );
        }
    }
}