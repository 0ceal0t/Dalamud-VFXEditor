using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Character {
    public class SelectedPap {
        // Idle, MoveA, MoveB
        public List<SelectPath> General;

        // Pose # -> Start, Loop
        public List<SelectPathGroup> Poses;

        public List<SelectPath> FacePaths;

        public string GroundStart, Jmn, ChairStart, Sit, Umbrella, Pack, Torch, GatlingGun, GatlingIdle, Shovel;
        public List<SelectPathGroup> GroundSitPoses;
        public List<SelectPathGroup> ChairSitPoses;
        public List<SelectPathGroup> OrnamentPoses;
    }

    public class CharacterTabPap : SelectItemTab<CharacterRow, SelectedPap> {
        public CharacterTabPap( SelectDialog dialog, string name ) : base( dialog, name, "Character" ) { }

        // ===== LOADING =====

        public override void LoadData() => CharacterTab.Load( Items );

        public override void LoadSelection( CharacterRow item, out SelectedPap loaded ) {
            var jmn = item.GetPap( "emote/jmn" );
            var groundStart = item.GetPap( "event_base/event_base_ground_start" );
            var sit = item.GetPap( "emote/sit" );
            var chairStart = item.GetPap( "event_base/event_base_chair_start" );
            //ornaments
            var umbrella = item.GetOrnamentResidentPap( "ot_m6001/resident/ornament" );
            var pack = item.GetOrnamentResidentPap( "ot_m6008/resident/ornament" );
            var torch = item.GetOrnamentResidentPap( "ot_m6011/resident/ornament" ); //shared by lantern
            var gatling = item.GetOrnamentResidentPap( "ot_m6016/resident/ornament" );
            var gatlingIdle = item.GetOrnamentResidentPap( "bt_common/ornament_sp/m6016/onm_pose01_loop" );
            var shovel = item.GetOrnamentResidentPap( "ot_m6017/resident/ornament" );

            loaded = new SelectedPap {
                General = SelectDataUtils.FileExistsFilter( [
                    new( "Idle", item.GetPap( "resident/idle" ) ),
                    new( "Move A", item.GetPap( "resident/move_a" ) ),
                    new( "Move B", item.GetPap( "resident/move_b" ) ),
                    new( "Dead", item.GetPap( "resident/original" ) ),
                    new( "Idle (Swim)", item.GetPap( "resident/swo_idle" ) ),
                    new( "Swim A", item.GetPap( "resident/swo_move_a" ) ),
                    new( "Swim B", item.GetPap( "resident/swo_move_b" ) ),
                    new( "Idle (Underwater)", item.GetPap( "resident/swu_idle" ) ),
                    new( "Underwater A", item.GetPap( "resident/swu_move_a" ) ),
                    new( "Underwater B", item.GetPap( "resident/swu_move_b" ) ),
                    new( "Dead (Underwater)", item.GetPap( "resident/swim_original" ) )
                ] ),
                Poses = GetPoses( "Pose", "", item.GetStartPap, item.GetLoopPap ),
                GroundSitPoses = GetPoses( "Ground Sit Pose", "j_", item.GetStartPap, item.GetLoopPap ),
                ChairSitPoses = GetPoses( "Chair Sit Pose", "s_", item.GetStartPap, item.GetLoopPap ),
                OrnamentPoses = GetPoses( "Umbrella Pose", "onm_", item.GetOrnamentStartPap, item.GetOrnamentLoopPap ),
                FacePaths = item.Data.GetFaceSkeletonPaths( id => $"chara/human/{item.SkeletonId}/animation/f{id:D4}/resident/face.pap" ),
                Jmn = Dalamud.DataManager.FileExists( jmn ) ? jmn : null,
                GroundStart = Dalamud.DataManager.FileExists( groundStart ) ? groundStart : null,
                Sit = Dalamud.DataManager.FileExists( sit ) ? sit : null,
                ChairStart = Dalamud.DataManager.FileExists( chairStart ) ? chairStart : null,
                //ornaments
                Umbrella = Dalamud.DataManager.FileExists( umbrella ) ? umbrella : null,
                Pack = Dalamud.DataManager.FileExists( pack ) ? pack : null,
                Torch = Dalamud.DataManager.FileExists( torch ) ? torch : null,
                GatlingGun = Dalamud.DataManager.FileExists( gatling ) ? gatling : null,
                GatlingIdle = Dalamud.DataManager.FileExists( gatlingIdle ) ? gatlingIdle : null,
                Shovel = Dalamud.DataManager.FileExists( shovel ) ? shovel : null,
            };
        }

        private static List<SelectPathGroup> GetPoses( string label, string prefix, Func<int, string, string> getStart, Func<int, string, string> getLoop ) {
            var poses = new List<SelectPathGroup>();
            for( var i = 1; i <= SelectDataUtils.MaxChangePoses; i++ ) {
                var start = getStart( i, prefix );
                var loop = getLoop( i, prefix );
                if( !Dalamud.DataManager.FileExists( start ) || !Dalamud.DataManager.FileExists( loop ) ) continue;
                poses.Add( new( $"{label} {i}", [
                    new( "Start", start ),
                    new( "Loop", loop )
                ] ) );
            }
            return poses;
        }

        // ===== DRAWING ======

        protected override void DrawSelected() {
            using var tabBar = ImRaii.TabBar( "Tabs" );
            if( !tabBar ) return;

            if( ImGui.BeginTabItem( "General" ) ) {
                Dialog.DrawPaths( Loaded.General, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Poses" ) ) {
                Dialog.DrawPathGroups( Loaded.Poses, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Ground Sit" ) ) {
                Dialog.DrawPaths( [
                    new( "Ground Start", Loaded.GroundStart ),
                    new( "Ground Sit Default", Loaded.Jmn )
                ], Selected.Name, SelectResultType.GameCharacter );

                ImGui.Separator();
                Dialog.DrawPathGroups( Loaded.GroundSitPoses, Selected.Name, SelectResultType.GameCharacter );

                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Chair Sit" ) ) {
                Dialog.DrawPaths( [
                    new( "Chair Start", Loaded.ChairStart ),
                    new( "Chair Sit Default", Loaded.Sit )
                ], Selected.Name, SelectResultType.GameCharacter );

                ImGui.Separator();
                Dialog.DrawPathGroups( Loaded.ChairSitPoses, Selected.Name, SelectResultType.GameCharacter );

                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Fashion Accessory" ) ) {
                Dialog.DrawPaths( [
                    new( "Move (Umbrella)", Loaded.Umbrella ),
                    new( "Move (Backpack)", Loaded.Pack ),
                    new( "Move (Torch/Lantern)", Loaded.Torch ),
                    new( "Move (Gatling Gun)", Loaded.GatlingGun ),
                    new( "Idle (Gatling Gun)", Loaded.GatlingIdle ),
                    new( "Move (Shovel)", Loaded.Shovel )
                ], Selected.Name, SelectResultType.GameCharacter );

                ImGui.Separator();
                Dialog.DrawPathGroups( Loaded.OrnamentPoses, Selected.Name, SelectResultType.GameCharacter );

                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Faces" ) ) {
                Dialog.DrawPaths( Loaded.FacePaths, Selected.Name, SelectResultType.GameCharacter );
                ImGui.EndTabItem();
            }
        }
    }
}