using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using System.Linq;
using VfxEditor.Data.Command;
using VfxEditor.Parsing;
using VfxEditor.Parsing.Double;
using VfxEditor.Parsing.Int;
using VfxEditor.Ui.NodeGraphViewer.Nodes;
using VfxEditor.Utils;

namespace VfxEditor.Formats.KdbFormat.Nodes {
    public class KdbSlot : StoredSlot {
        public readonly ConnectionType Type;
        public readonly Dictionary<Slot, KdbSlotData> Data = [];

        public KdbSlot( ConnectionType type, bool acceptMultiple = false ) : base( $"{type}", acceptMultiple ) {
            Type = type;
        }

        public override bool HasPopup => true;

        public override void DrawPopup( Slot target ) {
            var data = GetData( target );
            data.Draw();
            if( AcceptMultiple ) DrawId( target, data );
        }

        private void DrawId( Slot target, KdbSlotData data ) {
            var used = GetUsedIds( target );

            var value = data.Id.Value;
            if( ImGui.InputInt( "ID", ref value, step: 1 ) && value != data.Id.Value && value >= 0 && !used.Contains( value ) ) data.Id.Update( value );
            UiUtils.Tooltip( "The number used to refer to this input in expressions, such as \"var 2\". Each input needs a different one" );

            if( used.Count > 0 ) ImGui.TextDisabled( $"Already used: {string.Join( ", ", used.Order() )}" );
            if( used.Contains( data.Id.Value ) ) ImGui.TextColored( UiUtils.RED_COLOR, "WARNING: Another input has the same ID" );
        }

        public HashSet<int> GetUsedIds( Slot exclude = null ) =>
            [.. GetConnections().Where( x => x != exclude && Data.ContainsKey( x ) ).Select( x => Data[x].Id.Value )];

        public int GetFreeId( Slot exclude = null ) {
            var used = GetUsedIds( exclude );
            var id = 0;
            while( used.Contains( id ) ) id++;
            return id;
        }

        public override ICommand GetConnectCommand( Slot target ) => new KdbSlotConnectCommand( this, target );

        public KdbSlotData GetData( Slot target ) {
            if( Data.TryGetValue( target, out var data ) ) return data;

            var newData = new KdbSlotData();
            newData.Id.Value = GetFreeId( target );
            Data[target] = newData;
            return newData;
        }

        public void Connect( Slot target, ParsedFnvHash name, double coeff, uint unknown, int id ) {
            Connect( target );
            Data[target] = new( name, coeff, unknown, id );
        }
    }

    public class KdbSlotData {
        public readonly ParsedFnvHash Name = new( "Name" );
        public readonly ParsedDouble Coeff = new( "Coefficient", 1 );
        public readonly ParsedUInt Unknown = new( "Unknown", 0 );
        public readonly ParsedInt Id = new( "ID" );

        public KdbSlotData() { }

        public KdbSlotData( ParsedFnvHash name, double coeff, uint unknown, int id ) {
            Name = name;
            Coeff.Value = coeff;
            Unknown.Value = unknown;
            Id.Value = id;
        }

        public void Draw() {
            using var _ = ImRaii.PushId( "SlotData" );
            Name.Draw();
            Coeff.Draw();
            Unknown.Draw();
        }
    }
}