using RPGMod.Common.Systems;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace RPGMod.Content.Items;

/// <summary>
/// Сброс древа. Раньше предмет крафтился и сбрасывал дерево бесплатно; теперь
/// сброс платный и выполняется через окно персонажа, поэтому предмет остаётся
/// только для старых сохранений и открывает ту же услугу.
/// </summary>
public class TreeResetItem : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 32;
        Item.height = 32;
        Item.maxStack = Item.CommonMaxStack;
        Item.consumable = false;
        Item.useStyle = ItemUseStyleID.DrinkLiquid;
        Item.useTime = Item.useAnimation = 30;
        Item.UseSound = SoundID.Item3;
        Item.rare = ItemRarityID.Green;
    }

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer)
        {
            // Открываем окно сброса: цена показывается до подтверждения.
            UI.CharacterUISystem.OpenResetWindow(ResetPricing.ResetScope.Full);
        }
        return true;
    }

    public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> tooltips)
    {
        foreach (var line in tooltips)
            if (line.Mod == "Terraria" && line.Name == "Tooltip0")
                line.Text = Language.GetTextValue("Mods.RPGMod.UI.TreeResetVanillaTooltip");
    }
}
