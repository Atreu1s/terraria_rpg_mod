using System.IO;
using RPGMod.Common;
using RPGMod.Common.Systems;
using Terraria.ModLoader;

namespace RPGMod;

/// <summary>Главный класс мода. Здесь только приём сетевых пакетов.</summary>
public class RPGMod : Mod
{
    public override void Load()
    {
        // Платному сбросу нужен экземпляр мода для отправки пакетов.
        ResetService.Mod = this;
    }

    public override void HandlePacket(BinaryReader reader, int whoAmI)
        => Networking.HandlePacket(this, reader, whoAmI);
}
