using System.Collections.Generic;
using System.Linq;

namespace VfxEditor.Select.Tabs.Npc {
    public class NpcTabMdl : NpcTab {
        public NpcTabMdl( SelectDialog dialog, string name ) : base( dialog, name ) { }

        protected override void GetLoadedFiles( NpcRow item, NpcFilesStruct files, out List<string> loaded ) {
            loaded = item.IsMonster ?
                [item.GetMdlPath( "" )] :
                [.. new List<string>() {
                    item.GetMdlPath( "met" ),
                    item.GetMdlPath( "glv" ),
                    item.GetMdlPath( "dwn" ),
                    item.GetMdlPath( "sho" ),
                    item.GetMdlPath( "top" )
                }.Where( Dalamud.DataManager.FileExists )];
        }
    }
}