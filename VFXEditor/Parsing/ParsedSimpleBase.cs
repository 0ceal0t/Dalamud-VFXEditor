using Dalamud.Interface.Utility.Raii;
using System;
using System.Collections.Generic;
using VfxEditor.Data.Command;
using VfxEditor.Data.Copy;

namespace VfxEditor.Parsing {
    public abstract class ParsedSimpleBase<T> : ParsedBase {
        public readonly string Name;

        protected bool InTable => Name.StartsWith( "##", StringComparison.Ordinal );

        public T Value = default;
        public Action OnChangeAction;

        public ParsedSimpleBase( string name, T value ) : this( name ) {
            Value = value;
        }

        public ParsedSimpleBase( string name ) {
            Name = name;
        }

        protected bool CopyPaste() {
            CopyManager.TrySetValue( this, Name, Value );
            if( CopyManager.TryGetValue<T>( this, Name, out var val ) ) {
                // If it's the same, don't replace anything which depends on the value
                var changed = !EqualityComparer<T>.Default.Equals( Value, val );
                CommandManager.Paste( changed ? GetUpdateCommand( Value, val ) : new ParsedSimpleCommand<T>( this, val, OnChangeAction ) );
                return true;
            }
            return false;
        }

        public override void Draw() {
            using var _ = ImRaii.PushId( Name );
            CopyPaste();
            DrawBody();
        }

        protected abstract void DrawBody();

        // Used for both editing and pasting. Override this if something else needs to be updated along with the value
        protected virtual ICommand GetUpdateCommand( T prevValue, T value ) => new ParsedSimpleCommand<T>( this, prevValue, value, OnChangeAction );

        public void Update( T prevValue, T value ) => CommandManager.Add( GetUpdateCommand( prevValue, value ) );

        public void Update( T value ) => Update( Value, value );
    }
}