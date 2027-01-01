using VfxEditor.Select.Base;

namespace VfxEditor.Select.Tabs.Npc {
    public enum NpcType {
        Demihuman = 2,
        Monster = 3
    }

    public abstract class NpcRowBase : ISelectItem {
        public readonly string Name;
        public readonly int ModelId;
        public readonly NpcType Type;

        public bool IsMonster => Type == NpcType.Monster;
        public string ModelString => ( IsMonster ? "m" : "d" ) + $"{ModelId:D4}";

        public NpcRowBase( string name, int modelId, NpcType type ) {
            Name = name;
            ModelId = modelId;
            Type = type;
        }

        public string GetName() => Name;
    }
}