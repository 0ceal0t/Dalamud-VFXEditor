using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Job {
    public class SelectedJob {
        // Race -> Idle, MoveA, MoveB
        public List<SelectPathGroup> General;
        // Race -> Start, Loop
        public List<SelectPathGroup> Poses;
        // Race -> Auto1, Auto2, ...
        public List<SelectPathGroup> AutoAttack;
    }

    public class JobTab : SelectItemTab<JobRow, SelectedJob> {
        public JobTab( SelectDialog dialog, string name ) : base( dialog, name, "Job" ) { }

        public override void LoadData() {
            foreach( var item in SelectDataUtils.JobAnimationIds ) Items.Add( new JobRow( item.Key, item.Value ) );
        }

        public override void LoadSelection( JobRow item, out SelectedJob loaded ) {
            var general = new List<SelectPathGroup>();
            var poses = new List<SelectPathGroup>();
            var autoAttack = new List<SelectPathGroup>();

            var jobId = item.Id;
            var movementJobId = SelectDataUtils.JobMovementOverride.TryGetValue( item.Name, out var _movement ) ? _movement : jobId;
            var drawJobId = SelectDataUtils.JobDrawOverride.TryGetValue( item.Name, out var _draw ) ? _draw : jobId;
            var autoJobId = SelectDataUtils.JobAutoOverride.TryGetValue( item.Name, out var _auto ) ? _auto : jobId;

            foreach( var race in SelectDataUtils.CharacterRaces ) {
                var skeleton = race.Id;

                // General

                var idlePath = SelectDataUtils.GetSkeletonPath( skeleton, $"{jobId}/resident/idle.pap" );
                var movePathA = SelectDataUtils.GetSkeletonPath( skeleton, $"{movementJobId}/resident/move_a.pap" );
                var movePathB = SelectDataUtils.GetSkeletonPath( skeleton, $"{movementJobId}/resident/move_b.pap" );
                var drawPath = SelectDataUtils.GetSkeletonPath( skeleton, $"{drawJobId}/resident/sub.pap" );

                general.Add( new( race.Name, SelectDataUtils.FileExistsFilter( [
                    new( "Idle", idlePath ),
                    new( "Move A", movePathA ),
                    new( "Move B", movePathB ),
                    new( "Draw Weapon", drawPath )
                ] ) ) );

                // Pose

                var start = SelectDataUtils.GetSkeletonPath( skeleton, $"{jobId}/emote/b_pose01_start.pap" );
                var loop = SelectDataUtils.GetSkeletonPath( skeleton, $"{jobId}/emote/b_pose01_loop.pap" );

                if( Dalamud.DataManager.FileExists( start ) && Dalamud.DataManager.FileExists( loop ) ) {
                    poses.Add( new( race.Name, [
                        new( "Start", start ),
                        new( "Loop", loop )
                    ] ) );
                }

                // Auto

                var autoPaths = new List<string>();

                for( var i = 1; i <= 3; i++ ) {
                    var autoPath = SelectDataUtils.GetSkeletonPath( skeleton, $"{autoJobId}/battle/auto_attack{i}.pap" );
                    var autoShotPath = SelectDataUtils.GetSkeletonPath( skeleton, $"{autoJobId}/battle/auto_attack_shot{i}.pap" );
                    if( Dalamud.DataManager.FileExists( autoPath ) ) autoPaths.Add( autoPath );
                    if( Dalamud.DataManager.FileExists( autoShotPath ) ) autoPaths.Add( autoShotPath );
                }

                autoAttack.Add( new( race.Name, [.. autoPaths.Select( ( path, idx ) => new SelectPath( $"Auto-Attack {idx + 1}", path ) )] ) );
            }

            loaded = new() {
                General = general,
                Poses = poses,
                AutoAttack = autoAttack
            };
        }

        protected override void DrawSelected() {
            using var tabBar = ImRaii.TabBar( "Tabs" );
            if( !tabBar ) return;

            if( ImGui.BeginTabItem( "General" ) ) {
                Dialog.DrawPathGroups( Loaded.General, Selected.Name, SelectResultType.GameJob );
                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Poses" ) ) {
                Dialog.DrawPathGroups( Loaded.Poses, Selected.Name, SelectResultType.GameJob );
                ImGui.EndTabItem();
            }
            if( ImGui.BeginTabItem( "Auto-Attack" ) ) {
                Dialog.DrawPathGroups( Loaded.AutoAttack, Selected.Name, SelectResultType.GameJob );
                ImGui.EndTabItem();
            }
        }
    }
}