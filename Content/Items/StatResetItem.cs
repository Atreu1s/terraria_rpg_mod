using RPGMod.Common.Systems;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGMod.Content.Items;

/// <summary>
/// Сброс очков статов. Раньше предмет крафтился и сбрасывал статы бесплатно;
/// теперь сброс платный и выполняется через окно персонажа, поэтому предмет
/// остаётся только для старых сохранений и открывает ту же услугу.
/// </summary>
public class StatResetItem : ModItem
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
        Item.rare = ItemRarityID.Blue;
    }

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer)
        {
            // Открываем окно сброса: цена показывается до подтверждения.
            UI.CharacterUISystem.OpenResetWindow(ResetPricing.ResetScope.Stats);
        }
        return true;
    }
}
