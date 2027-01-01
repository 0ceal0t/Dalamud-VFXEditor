using VfxEditor.Formats.MdlFormat;
using VfxEditor.Select.Tabs.Character;
using VfxEditor.Select.Tabs.Items;
using VfxEditor.Select.Tabs.Npc;
using VfxEditor.Select.Tabs.NpcID;

namespace VfxEditor.Select.Formats {
    public class MdlSelectDialog : SelectDialog {
        public MdlSelectDialog( string id, MdlManagerWindow window, bool isSourceDialog ) : base( id, "mdl", window, isSourceDialog ) {
            GameTabs.AddRange( [
                new ItemTabMdl( this, "Item" ),
                new CharacterTabMdl( this, "Character" ),
                new NpcTabMdl( this, "Npc" ),
            ] );
        }
    }
}