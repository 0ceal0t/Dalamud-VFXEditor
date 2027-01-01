using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using VfxEditor.Formats.TmbFormat;
using VfxEditor.Select.Tabs.Actions;
using VfxEditor.Select.Tabs.Common;
using VfxEditor.Select.Tabs.Emotes;
using VfxEditor.Select.Tabs.Npc;
using VfxEditor.Select.Tabs.NpcID;
using VfxEditor.Spawn;
using VfxEditor.Utils;

namespace VfxEditor.Select.Formats {
    public class TmbSelectDialog : SelectDialog {
        public TmbSelectDialog( string id, TmbManagerWindow window, bool isSourceDialog ) : base( id, "tmb", window, isSourceDialog ) {
            GameTabs.AddRange( [
                new ActionTabTmb( this, "Action" ),
                new ActionTabTmb( this, "Non-Player Action", nonPlayer: true ),
                new EmoteTabTmb( this, "Emote" ),
                new NpcTabTmb( this, "Npc" ),
                new NpcIDTabTmb( this, "NpcID" ),
                new CommonTabTmb( this, "Common" )
            ] );
        }

        public override bool CanPlay => true;

        public override void PlayButton( string path ) {
            using var font = ImRaii.PushFont( UiBuilder.IconFont );

            if( TmbSpawn.CanReset ) {
                if( ImGui.Button( FontAwesomeIcon.Stop.ToIconString() ) ) TmbSpawn.Reset();
            }
            else {
                if( ImGui.Button( FontAwesomeIcon.Play.ToIconString() ) ) TmbSpawn.Apply( path );
            }
            UiUtils.Tooltip( "Play action" );
        }
    }
}