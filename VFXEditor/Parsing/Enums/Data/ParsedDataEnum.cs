using System;
using VfxEditor.Data.Command;

namespace VfxEditor.Parsing.Enums.Data {
    public class ParsedDataEnum<T, S> : ParsedEnum<T> where T : Enum where S : class, IData {
        private readonly IItemWithData<S> Item;

        public ParsedDataEnum( IItemWithData<S> item, string name, T value, int size = 4 ) : base( name, value, size ) {
            Item = item;
        }

        public ParsedDataEnum( IItemWithData<S> item, string name, int size = 4 ) : base( name, size ) {
            Item = item;
        }

        protected override ICommand GetUpdateCommand( T prevValue, T value ) =>
            new ParsedDataEnumCommand<T, S>( new ParsedSimpleCommand<T>( this, prevValue, value ), Item );
    }
}