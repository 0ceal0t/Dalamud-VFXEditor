using Dalamud.Bindings.ImGui;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using VfxEditor.Formats.AvfxFormat.Nodes;
using VfxEditor.Formats.AvfxFormat.Nodes.Select;
using VfxEditor.Formats.AvfxFormat.Scheduler;
using VfxEditor.Ui.NodeGraphViewer.Nodes;

namespace VfxEditor.Formats.AvfxFormat.Views.Graph {
    public class AvfxGraphNode : Node<AvfxGraphSlot> {
        private const float LabelPadding = 30f;

        public readonly AvfxNode Item;
        private readonly AvfxGraphViewer Graph;

        private readonly Dictionary<(AvfxNodeSelect, int), AvfxGraphInput> InputCache = [];
        private Vector2? ItemBodySize = null;

        public AvfxGraphSlot Output => Outputs.FirstOrDefault();

        public override bool InputsOnRight => false;

        protected override Vector2 BodySize {
            get {
                var size = base.BodySize;
                foreach( var input in Inputs ) size.X = Math.Max( size.X, ImGui.CalcTextSize( input.GetLabel() ).X + LabelPadding );

                return ItemBodySize == null ? size : Vector2.Max( size, ItemBodySize.Value );
            }
        }

        public AvfxGraphNode( AvfxGraphViewer graph, AvfxNode item ) : base() {
            Graph = graph;
            Item = item;
            Name = "";
            SetStyle( Style, item );
            if( item is AvfxScheduler ) Outputs.Clear(); // nothing can select these
        }

        public static void SetStyle( NodeStyle style, AvfxNode item ) {
            style.AccentColor = ImGui.ColorConvertU32ToFloat4( item.GraphColor );
            style.HandleOpacity = (0.8f, 1f); // the color shows which type of node it is
            style.SlotOpacity = (0.8f, 1f);
        }

        // The inputs depend on the item, which isn't set yet when this is called. See Update()
        protected override List<AvfxGraphSlot> GetInputSlots() => [];

        protected override List<AvfxGraphSlot> GetOutputSlots() => [new AvfxGraphOutput()];

        // Match the current state of the item
        public void Update( bool showEmpty ) {
            var changed = false;
            var slots = new List<AvfxGraphSlot>();

            foreach( var select in Item.Selectors ) {
                if( !select.IsActive ) continue;

                for( var idx = 0; idx < select.Count; idx++ ) {
                    if( !showEmpty && select.GetSelectedNode( idx ) == null ) continue;

                    if( !InputCache.TryGetValue( (select, idx), out var slot ) ) {
                        slot = new( Graph, select, idx );
                        InputCache[(select, idx)] = slot;
                    }
                    changed |= slot.UpdateLabel();
                    slots.Add( slot );
                }
            }

            var text = Item.GetText();
            var bodySize = Item.GetNodeBodySize();
            if( !changed && Name == text && ItemBodySize == bodySize && Inputs.SequenceEqual( slots ) ) return;
            Name = text;
            ItemBodySize = bodySize;
            SetInputs( slots );
        }

        protected override void DrawBody( ImDrawListPtr drawList, float canvasScaling, Vector2 nodePos, Vector2 nodeSize ) => Item.DrawNodeBody( drawList, canvasScaling, nodePos, nodeSize, Style );
    }
}