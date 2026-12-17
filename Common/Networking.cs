using System.IO;
using RPGMod.Common.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGMod.Common;

/// <summary>Типы сетевых сообщений мода (первый байт каждого ModPacket).</summary>
public enum MessageType : byte
{
    /// <summary>Сервер → клиент: «тебе +N опыта» (клиент начисляет сам).</summary>
    GainXP,
    /// <summary>Клиент ↔ сервер: полное состояние RPGPlayer (сервер пересылает остальным).</summary>
    SyncPlayer,
    /// <summary>Клиент → сервер: отладочная установка флагов боссов (/rpg downed).</summary>
    DebugDowned,
    /// <summary>Клиент ↔ сервер: стаки «Тысячи укусов» и метки хлыста призывателя на NPC.</summary>
    SummonerStacks,
    RogueBleed,
    /// <summary>Клиент → сервер: запрос цены платного сброса (область + использованный бесплатный тир).</summary>
    ResetQuote,
    /// <summary>Сервер → клиент: цена платного сброса или причина отказа.</summary>
    ResetQuoteReply,
    /// <summary>Клиент → сервер: подтверждение платного сброса (область + nonce для идемпотентности).</summary>
    ResetRequest,
    /// <summary>Сервер → клиент: подтверждение сброса или причина отказа.</summary>
    ResetReply,
}

/// <summary>
/// Обработка входящих пакетов. Аналогия: switch по action.type в reducer'е.
/// </summary>
public static class Networking
{
    public static void HandlePacket(Mod mod, BinaryReader reader, int whoAmI)
    {
        var type = (MessageType)reader.ReadByte();
        switch (type)
        {
            case MessageType.GainXP:
            {
                long amount = reader.ReadInt64();
                if (Main.netMode == NetmodeID.MultiplayerClient)
                    Main.LocalPlayer.GetModPlayer<RPGPlayer>().GainXP(amount);
                break;
            }
            case MessageType.SyncPlayer:
            {
                byte playerIndex = reader.ReadByte();
                // На сервере доверяем только индексу отправителя.
                if (Main.netMode == NetmodeID.Server)
                    playerIndex = (byte)whoAmI;

                var rpg = Main.player[playerIndex].GetModPlayer<RPGPlayer>();
                rpg.ReceiveSync(reader);

                // Сервер пересылает изменения остальным клиентам.
                if (Main.netMode == NetmodeID.Server)
                    rpg.SyncPlayer(toWho: -1, fromWho: whoAmI, newPlayer: false);
                break;
            }
            case MessageType.DebugDowned:
            {
                string what = reader.ReadString();
                if (Main.netMode == NetmodeID.Server && Config.RPGConfig.Instance.DebugCommands)
                {
                    Commands.RPGCommand.ApplyDowned(what);
                    NetMessage.SendData(MessageID.WorldData);
                }
                break;
            }
            case MessageType.SummonerStacks:
                Players.Nodes.SummonerNodeNetwork.Receive(reader, whoAmI);
                break;
            case MessageType.RogueBleed:
                NPCs.RogueBleedNPC.Receive(reader, whoAmI);
                break;
            case MessageType.ResetQuote:
            {
                byte scope = reader.ReadByte();
                if (Main.netMode == NetmodeID.Server)
                    Systems.ResetService.HandleQuote(mod, whoAmI, scope);
                break;
            }
            case MessageType.ResetQuoteReply:
            {
                byte scope = reader.ReadByte();
                long price = reader.ReadInt64();
                var reason = (Systems.ResetService.DenyReason)reader.ReadByte();
                reader.ReadInt64(); // nonce в ответе на цену не нужен
                if (Main.netMode == NetmodeID.MultiplayerClient)
                    Systems.ResetService.ReceiveQuote(scope, price, reason);
                break;
            }
            case MessageType.ResetRequest:
            {
                byte scope = reader.ReadByte();
                long nonce = reader.ReadInt64();
                if (Main.netMode == NetmodeID.Server)
                    Systems.ResetService.HandleRequest(mod, whoAmI, scope, nonce);
                break;
            }
            case MessageType.ResetReply:
            {
                byte scope = reader.ReadByte();
                long price = reader.ReadInt64();
                var reason = (Systems.ResetService.DenyReason)reader.ReadByte();
                long nonce = reader.ReadInt64();
                if (Main.netMode == NetmodeID.MultiplayerClient)
                    Systems.ResetService.ReceiveReply(scope, price, reason, nonce);
                break;
            }
            default:
                mod.Logger.Warn($"Unknown RPGMod packet type: {type}");
                break;
        }
    }

    /// <summary>Отправить игроку опыт: в одиночной игре — сразу, на сервере — пакетом.</summary>
    public static void GiveXP(Mod mod, Player player, long amount)
    {
        if (amount <= 0)
            return;

        if (Main.netMode == NetmodeID.Server)
        {
            ModPacket packet = mod.GetPacket();
            packet.Write((byte)MessageType.GainXP);
            packet.Write(amount);
            packet.Send(toClient: player.whoAmI);
        }
        else if (Main.netMode == NetmodeID.SinglePlayer)
        {
            player.GetModPlayer<RPGPlayer>().GainXP(amount);
        }
    }
}
