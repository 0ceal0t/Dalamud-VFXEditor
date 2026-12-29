using System.Collections.Generic;
using System.Linq;

namespace VfxEditor.Formats.AvfxFormat.Nodes {
    public class UiNodeGraphItem {
        public int Level;
        public int Level2;
        public List<AvfxNode> Next;
    }

    public class UiNodeGraph {
        public Dictionary<AvfxNode, UiNodeGraphItem> Graph = [];
        public bool Outdated = false;
        public bool Cycle = false;

        public UiNodeGraph( AvfxNode node ) {
            ParseGraph( 0, node, [] );
            var level2Dict = new Dictionary<int, int>();
            foreach( var val in Graph.Values ) {
                if( level2Dict.ContainsKey( val.Level ) ) {
                    level2Dict[val.Level] += 1;
                    val.Level2 = level2Dict[val.Level];
                }
                else {
                    level2Dict[val.Level] = 0;
                    val.Level2 = 0;
                }
            }
        }

        public void ParseGraph( int level, AvfxNode node, HashSet<AvfxNode> visited ) {
            if( visited.Contains( node ) || Cycle ) {
                Cycle = true;
                return;
            }
            if( Graph.ContainsKey( node ) ) { // already defined
                PushBack( node, level );
            }
            else {
                visited.Add( node );
                var item = new UiNodeGraphItem {
                    Level = level,
                    Next = []
                };
                foreach( var parent in node.Parents.Select( x => x.Node ).Distinct() ) { // can be linked more than once
                    item.Next.Add( parent );
                    ParseGraph( level + 1, parent, [.. visited] );
                }
                Graph[node] = item;
            }
        }

        private void PushBack( AvfxNode node, int level ) {
            var item = Graph[node];
            if( level <= item.Level ) return; // already far enough back
            item.Level = level;
            foreach( var parent in item.Next ) PushBack( parent, level + 1 );
        }

        public void NowOutdated() {
            Outdated = true;
        }
    }
}