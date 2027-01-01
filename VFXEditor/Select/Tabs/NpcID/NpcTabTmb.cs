using System.Collections.Generic;
using VfxEditor.Select.Tabs.Npc;

namespace VfxEditor.Select.Tabs.NpcID {
    public class NpcIDTabTmb : NpcTab {
        public NpcIDTabTmb( SelectDialog dialog, string name ) : base( dialog, name ) { }

        protected override void GetLoadedFiles( NpcRow item, NpcFilesStruct files, out List<string> loaded ) {
            loaded = files.tmb;
        }
    }
}