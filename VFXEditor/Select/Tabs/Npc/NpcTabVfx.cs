using System.Collections.Generic;

namespace VfxEditor.Select.Tabs.Npc {
    public class NpcTabVfx : NpcTab {
        public NpcTabVfx( SelectDialog dialog, string name ) : base( dialog, name ) { }

        protected override void GetLoadedFiles( NpcRow item, NpcFilesStruct files, out List<string> loaded ) {
            loaded = files.vfx;
        }
    }
}