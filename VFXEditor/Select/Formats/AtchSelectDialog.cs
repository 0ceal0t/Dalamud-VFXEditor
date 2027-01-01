using VfxEditor.Formats.AtchFormat;
using VfxEditor.Select.Tabs.Character;
using VfxEditor.Select.Tabs.Npc;
using VfxEditor.Select.Tabs.NpcID;

namespace VfxEditor.Select.Formats {
    public class AtchSelectDialog : SelectDialog {
        public AtchSelectDialog( string id, AtchManagerWindow window, bool isSourceDialog ) : base( id, "atch", window, isSourceDialog ) {
            GameTabs.AddRange( [
                new NpcTabAtch( this, "Npc" ),
                new CharacterTabAtch( this, "Character" ),
            ] );
        }
    }
}