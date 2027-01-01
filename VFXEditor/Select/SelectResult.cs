using Newtonsoft.Json;
using System;

namespace VfxEditor.Select {
    public enum SelectResultType {
        Local,
        GamePath,
        GameItem,
        GameStatus,
        GameAction,
        GameZone,
        GameEmote,
        GameGimmick,
        GameCutscene,
        GameNpc,
        GameMusic,
        GameQuest,
        GameCharacter,
        GameJob,
        GameMisc,
        GameMount,
        GameHousing,
        GameUi
    }

    [Serializable]
    public class SelectResult {
        public SelectResultType Type;
        public string Name;
        public string DisplayString; // [PREFIX] Name
        public string Path;

        public SelectResult( SelectResultType type, string name, string displayString, string path ) {
            Type = type;
            Name = name;
            DisplayString = displayString;
            Path = path;
        }

        public static SelectResult FromLocal( string path ) => new( SelectResultType.Local, path, $"[LOCAL] {path}", path );

        public static SelectResult FromGamePath( string path ) => new( SelectResultType.GamePath, path, $"[GAME] {path}", path );

        public static SelectResult FromItem( SelectResultType type, string name, string path ) => new( type, name, $"{GetPrefix( type )} {name}", path );

        public static string GetPrefix( SelectResultType type ) => $"[{type.ToString().ToUpperInvariant().Replace( "GAME", "" )}]";

        [JsonIgnore]
        public string ShortName => string.IsNullOrEmpty( Name ) ? DisplayString.Split( "]" )[^1] : Name;

        public bool CompareTo( SelectResult other ) => Type == other.Type && DisplayString == other.DisplayString && Path == other.Path;
    }
}