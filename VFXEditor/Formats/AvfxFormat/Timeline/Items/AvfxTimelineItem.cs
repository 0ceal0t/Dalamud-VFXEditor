using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.IO;
using VfxEditor.Data.Command;
using VfxEditor.Formats.AvfxFormat.Assign;
using VfxEditor.Formats.AvfxFormat.Base;
using VfxEditor.Formats.AvfxFormat.Binder;
using VfxEditor.Formats.AvfxFormat.Components.Bool;
using VfxEditor.Formats.AvfxFormat.Components.Int;
using VfxEditor.Formats.AvfxFormat.Effector;
using VfxEditor.Formats.AvfxFormat.Emitter;
using VfxEditor.Formats.AvfxFormat.Nodes.Select;
using VfxEditor.Formats.AvfxFormat.Workspace;
using VfxEditor.Ui.Interfaces;

namespace VfxEditor.Formats.AvfxFormat.Timeline.Items {
    public class AvfxTimelineItem : AvfxWorkspaceSubItem {
        public readonly AvfxTimeline Timeline;
        public readonly AvfxTimelineItemRow Row;

        public readonly AvfxBool Enabled = new( "Enabled", "bEna" );
        public readonly AvfxInt StartTime = new( "Start Time", "StTm" );
        public readonly AvfxInt EndTime = new( "End Time", "EdTm" );
        public readonly AvfxInt BinderIdx = new( "Binder Index", "BdNo", value: -1 );
        public readonly AvfxInt EffectorIdx = new( "Effector Index", "EfNo", value: -1 );
        public readonly AvfxInt EmitterIdx = new( "Emitter Index", "EmNo", value: -1 );
        public readonly AvfxInt Platform = new( "Platform", "Plfm" );
        public readonly AvfxInt ClipIdx = new( "Clip Index", "ClNo" );

        private readonly List<AvfxBase> Parsed;

        public AvfxNodeSelect<AvfxBinder> BinderSelect;
        public AvfxNodeSelect<AvfxEmitter> EmitterSelect;
        public AvfxNodeSelect<AvfxEffector> EffectorSelect;

        private readonly List<IUiItem> Display;

        public AvfxTimelineItem( AvfxTimeline timeline, bool initNodeSelects ) {
            Timeline = timeline;
            Row = new( this );

            Parsed = [
                Enabled,
                StartTime,
                EndTime,
                BinderIdx,
                EffectorIdx,
                EmitterIdx,
                Platform,
                ClipIdx
            ];
            foreach( var item in Parsed ) item.SetAssigned( false );

            if( initNodeSelects ) InitializeNodeSelects();

            Display = [
                Enabled,
                StartTime,
                EndTime,
                Platform
            ];
        }

        public AvfxTimelineItem( AvfxTimeline timeline, bool initNodeSelects, byte[] data ) : this( timeline, initNodeSelects ) {
            using var buffer = new MemoryStream( data );
            using var reader = new BinaryReader( buffer );
            AvfxBase.ReadNested( reader, Parsed, data.Length );
        }

        public void InitializeNodeSelects() {
            BinderSelect = new AvfxNodeSelect<AvfxBinder>( Timeline, "Target Binder", Timeline.NodeGroups.Binders, BinderIdx, GetOwnerLabel );
            EmitterSelect = new AvfxNodeSelect<AvfxEmitter>( Timeline, "Target Emitter", Timeline.NodeGroups.Emitters, EmitterIdx, GetOwnerLabel );
            EffectorSelect = new AvfxNodeSelect<AvfxEffector>( Timeline, "Target Effector", Timeline.NodeGroups.Effectors, EffectorIdx, GetOwnerLabel );
        }

        // Not GetText(), since by default that's the name of the selected node
        private string GetOwnerLabel() => string.IsNullOrEmpty( Renamed ) ? $"Item {GetIdx()}" : Renamed;

        public void SetSelectorsEnabled( bool enabled ) {
            BinderSelect.SetEnabled( enabled );
            EmitterSelect.SetEnabled( enabled );
            EffectorSelect.SetEnabled( enabled );
        }

        public void Write( BinaryWriter writer ) => AvfxBase.WriteNested( writer, Parsed );

        public override void Draw() {
            using var _ = ImRaii.PushId( "Item" );
            this.DrawRename();

            BinderSelect.Draw();
            EmitterSelect.Draw();
            EffectorSelect.Draw();
            AvfxBase.DrawItems( Display );

            var assigned = ClipIdx.IsAssigned();
            if( ImGui.Checkbox( "Clip Enabled", ref assigned ) ) {
                CommandManager.Add( new AvfxAssignCommand( ClipIdx, assigned ) );
            }
            ClipIdx.Draw();
        }

        public override string GetDefaultText() {
            if( EmitterIdx.Value != -1 ) return EmitterSelect.GetText();

            if( ClipIdx.IsAssigned() && ClipIdx.Value != -1 ) {
                if( ClipIdx.Value < Timeline.Clips.Count ) return Timeline.Clips[ClipIdx.Value].GetText();
                return $"Clip {ClipIdx.Value}";
            }

            if( EffectorIdx.IsAssigned() && EffectorSelect.Selected != null ) {
                return EffectorSelect.GetText();
            }

            return "[NONE]";
        }

        public override string GetWorkspaceId() => $"{Timeline.GetWorkspaceId()}/Item{GetIdx()}";

        public AvfxEmitter Emitter => EmitterSelect.Selected;

        public bool HasValue => EmitterIdx.Value >= 0 || ( ClipIdx.IsAssigned() && ClipIdx.Value >= 0 ) || ( EffectorIdx.IsAssigned() && EffectorSelect.Selected != null );
    }
}