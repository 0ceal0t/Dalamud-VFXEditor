using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using System.Linq;

namespace VfxEditor.Ui.Tools.Files {
    public abstract class ToolFileTab<T> {
        private const long RefreshMillis = 500;

        private readonly Dictionary<nint, (T Value, DateTime Time)> Cache = [];

        protected string Search = "";
        protected bool Filtered => !string.IsNullOrEmpty( Search );

        public void Draw() {
            ImGui.SetNextItemWidth( -1 );
            ImGui.InputTextWithHint( "##Search", "Search", ref Search, 255 );

            using var child = ImRaii.Child( "Child" );
            if( !child ) return;

            var now = DateTime.Now;
            foreach( var key in Cache.Where( x => ( now - x.Value.Time ).TotalMilliseconds > RefreshMillis ).Select( x => x.Key ).ToList() ) Cache.Remove( key );

            DrawFiles();
        }

        protected abstract void DrawFiles();

        protected T GetCached( nint address, Func<T> read ) {
            if( Cache.TryGetValue( address, out var cached ) ) return cached.Value;

            var value = read();
            Cache[address] = (value, DateTime.Now);
            return value;
        }
    }
}