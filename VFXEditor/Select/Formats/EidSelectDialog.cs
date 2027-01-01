using VfxEditor.Formats.EidFormat;
using VfxEditor.Select.Tabs.Character;
using VfxEditor.Select.Tabs.Skeleton;

namespace VfxEditor.Select.Formats {
    public class EidSelectDialog : SelectDialog {
        public EidSelectDialog( string id, EidManagerWindow window, bool isSourceDialog ) : base( id, "eid", window, isSourceDialog ) {
            GameTabs.AddRange( [
                new SkeletonTabNpc( this, "Npc", "eid", "eid"),
                new CharacterTabSkeleton( this, "Character", "eid", "eid", false ),
                new SkeletonTabMount( this, "Mount", "eid", "eid"),
            ] );
        }
    }
}