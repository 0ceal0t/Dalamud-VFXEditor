using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Lumina.Data;
using System;
using System.Collections.Generic;
using System.Text;
using VfxEditor.Utils;

namespace VfxEditor.Formats.PapFormat.Mlt {
    public class MltFile : FileResource {
        public readonly List<MltRow> Rows = [];

        public override void LoadFile() {
            Reader.BaseStream.Position = 0;

            // 0x20 header
            Reader.ReadUInt32(); // magic
            var version = Reader.ReadUInt32();
            var numLayers = Reader.ReadByte();
            var numRows = Reader.ReadByte();
            Reader.ReadBytes( 0x16 );

            if( numLayers != 64 || version != 0x01030000 ) {
                Dalamud.Error( "Invalid parameters in Mlt file" );
                return;
            }

            for( var i = 0; i < numRows; i++ ) Rows.Add( new( i, Reader ) );
        }

        public MltRow GetRow( int type ) => type >= 0 && type < Rows.Count ? Rows[type] : null;

        public bool Draw( ref int type ) {
            var ret = DrawCombo( ref type );
            var currentRow = GetRow( type );
            if( currentRow != null ) {
                UiUtils.HelpMarker( "These values are hard-coded in chara/xls/animation/MotionLineTable.mlt, and are based on the animation type" );
                ImGui.SameLine();
                UiUtils.DrawIntText( "Priority:", currentRow.Priority );
                ImGui.SameLine();
                UiUtils.DrawText( "Flags:", string.Join( ", ", currentRow.SetFlags ) );

                UiUtils.DrawText( "Skeleton Layers:", string.Join( ", ", currentRow.Layers ) );
            }

            return ret;
        }

        private bool DrawCombo( ref int type ) {
            using var id = ImRaii.PushId( "Mlt" );
            var currentRow = GetRow( type );

            using var combo = ImRaii.Combo( "Type", currentRow?.GetText() ?? $"[NONE: {type}]" );
            if( !combo ) return false;

            foreach( var row in Rows ) {
                var selected = row == currentRow;
                if( ImGui.Selectable( row.GetText(), selected ) ) {
                    type = row.Type;
                    return true;
                }
                if( selected ) ImGui.SetItemDefaultFocus();
            }

            return false;
        }
    }
}