using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using VfxEditor.Formats.AvfxFormat;
using VfxEditor.Select.Tabs.Actions;
using VfxEditor.Select.Tabs.Common;
using VfxEditor.Select.Tabs.Cutscenes;
using VfxEditor.Select.Tabs.Emotes;
using VfxEditor.Select.Tabs.Gimmick;
using VfxEditor.Select.Tabs.Housing;
using VfxEditor.Select.Tabs.Items;
using VfxEditor.Select.Tabs.JournalCutscene;
using VfxEditor.Select.Tabs.Mounts;
using VfxEditor.Select.Tabs.Npc;
using VfxEditor.Select.Tabs.NpcID;
using VfxEditor.Select.Tabs.Statuses;
using VfxEditor.Select.Tabs.Zone;
using VfxEditor.Spawn;
using VfxEditor.Utils;

namespace VfxEditor.Select.Formats {
    public class VfxSelectDialog : SelectDialog {
        public VfxSelectDialog( string id, AvfxManagerWindow window, bool isSourceDialog ) : base( id, "avfx", window, isSourceDialog ) {
            GameTabs.AddRange( [
                new ItemTabVfx( this, "Item" ),
                new ItemTabVfxAccessory( this, "Accessory"),
                new StatusTabVfx( this, "Status" ),
                new ActionTabVfx( this, "Action" ),
                new ActionTabVfx( this, "Non-Player Action", nonPlayer: true ),
                new EmoteTabVfx( this, "Emote" ),
                new ZoneTabVfx( this, "Zone" ),
                new GimmickTab( this, "Gimmick" ),
                new HousingTab( this, "Housing" ),
                new NpcTabVfx( this, "Npc" ),
                new NpcIDTabVfx( this, "NpcID" ),
                new MountTabVfx( this, "Mount" ),
                new CutsceneTab( this, "Cutscene" ),
                new JournalCutsceneTab( this, "Journal Cutscene" ),
                new CommonTabVfx( this, "Common" )
            ] );
        }

        public override bool CanPlay => true;

        public override void PlayButton( string path ) {
            using var font = ImRaii.PushFont( UiBuilder.IconFont );

            if( VfxSpawn.IsActive ) {
                if( ImGui.Button( FontAwesomeIcon.Pause.ToIconString() ) ) VfxSpawn.Clear();
            }
            else {
                if( ImGui.Button( FontAwesomeIcon.Play.ToIconString() ) ) VfxSpawn.OnSelf( path, false );
            }
            UiUtils.Tooltip( "Spawn VFX" );
        }

        public override void PlayPopupItems( string path ) {
            ImGui.Separator();

            using( ImRaii.Disabled( !VfxSpawn.IsActive ) ) {
                if( ImGui.Selectable( "De-Spawn" ) ) VfxSpawn.Clear();
            }
            using( ImRaii.Disabled( VfxSpawn.IsActive ) ) {
                if( ImGui.Selectable( "Self" ) ) VfxSpawn.OnSelf( path, false );
                if( ImGui.Selectable( "Ground" ) ) VfxSpawn.OnGround( path, false );
                if( ImGui.Selectable( "Target" ) ) VfxSpawn.OnTarget( path, false );
            }
        }
    }
}