using Lumina.Excel.Sheets;

namespace VfxEditor.Select.Tabs.Items {
    public class ItemRowArmor : ItemRow {
        public override string ImcPath => $"chara/{Prefix}/{ModelString}/{ModelString}.imc";

        public override int Variant => Ids.GearVariant;

        public override string RootPath => $"chara/{Prefix}/{ModelString}/vfx/eff/v" + ( IsAccessory ? "a" : "e" );

        public string Suffix => Type switch {
            ItemType.Head or ItemType.Glasses => "met",
            ItemType.Hands => "glv",
            ItemType.Legs => "dwn",
            ItemType.Feet => "sho",
            ItemType.Body => "top",
            ItemType.Ears => "ear",
            ItemType.Neck => "nek",
            ItemType.RFinger => "rir",
            ItemType.LFinger => "ril",
            ItemType.Wrists => "wrs",
            _ => "unk",
        };

        // Each slot in a set has its own IMC entry
        public override int? ImcPart => Type switch {
            ItemType.Head or ItemType.Glasses or ItemType.Ears => 0,
            ItemType.Body or ItemType.Neck => 1,
            ItemType.Hands or ItemType.Wrists => 2,
            ItemType.Legs or ItemType.RFinger => 3,
            ItemType.Feet or ItemType.LFinger => 4,
            _ => null,
        };

        public bool IsAccessory =>
            Type == ItemType.Ears ||
            Type == ItemType.Neck ||
            Type == ItemType.RFinger ||
            Type == ItemType.LFinger ||
            Type == ItemType.Wrists;

        public string Prefix => IsAccessory ? "accessory" : "equipment";

        public ItemRowArmor( Glasses glasses ) : base( glasses.Name.ToString(), glasses.RowId + 9999, ( uint )glasses.Icon, new( glasses.Model ), new( 0u ), null ) {
            ModelString = ( IsAccessory ? "a" : "e" ) + $"{Ids.Id1:D4}";
        }

        public ItemRowArmor( Item item ) : base( item ) {
            ModelString = ( IsAccessory ? "a" : "e" ) + $"{Ids.Id1:D4}";
        }

        public string GetMtrlPath( int id, string race, string suffix ) => $"chara/{Prefix}/{ModelString}/material/v{id:D4}/mt_{race}{ModelString}_{Suffix}_{suffix}.mtrl";

        public string GetMdlPath( string race ) => $"chara/{Prefix}/{ModelString}/model/{race}{ModelString}_{Suffix}.mdl";
    }
}