using System;
using VfxEditor.Select.Tabs.Npc;

namespace VfxEditor.Select.Tabs.NpcID {
    public class NpcRow : NpcRowBase {
        // m0001, d0001
        public NpcRow( string id ) : base( id, Convert.ToInt32( id.Substring( 1, 4 ) ), id[0] == 'd' ? NpcType.Demihuman : NpcType.Monster ) { }
    }
}