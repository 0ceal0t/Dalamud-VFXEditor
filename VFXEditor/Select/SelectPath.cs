using System.Collections.Generic;
using System.Linq;

namespace VfxEditor.Select {
    public readonly record struct SelectPath( string Label, string Path, uint Icon = 0 ) {
        public static List<SelectPath> Indexed( IEnumerable<string> paths ) => [.. paths.Select( ( path, idx ) => new SelectPath( $"#{idx}", path ) )];
    }

    public readonly record struct SelectPathGroup( string Label, List<SelectPath> Paths, uint Icon = 0 );
}