using System.Linq;
using VfxEditor.Select.Tabs.Npc;

namespace VfxEditor.Select.Tabs.NpcID {
    public abstract class NpcTab : NpcTabBase<NpcRow> {
        public NpcTab( SelectDialog dialog, string name ) : base( dialog, name, "NpcID" ) { }

        public override void LoadData() {
            LoadNpcFiles();
            foreach( var id in NpcFiles.Keys.Order() ) Items.Add( new NpcRow( id ) );
        }
    }
}