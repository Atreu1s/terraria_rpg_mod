using System;
using System.Collections.Generic;
using RPGMod.Common.Config;
using RPGMod.Common.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace RPGMod.Common.Systems;

/// <summary>
/// Платный сброс древа и статов.
///
/// Сервер отвечает за три вещи: называет цену (по серверному конфигу и своему
/// состоянию персонажа), проверяет, хватает ли денег, и не даёт оплатить один
/// сброс дважды — повторный запрос с тем же nonce отбрасывается.
///
/// Кошелёк списывает клиент: в Terraria клиент авторитетен над своим инвентарём,
/// поэтому серверное списание монет не дошло бы обратно до клиента и разошлось с
/// его кошельком. Серверную копию кошелька сервер использует только для проверки
/// «хватает ли денег». Это тот же уровень доверия, что и у остального мода:
/// состояние RPG персонажа и так приходит от клиента (см. Networking.cs).
///
/// Протокол: клиент спрашивает цену (ResetQuote) → показывает её игроку →
/// игрок подтверждает (ResetRequest) → сервер проверяет всё ещё раз и отвечает
/// (ResetReply) → клиент списывает деньги и применяет сброс.
/// </summary>
public static class ResetService
{
    /// <summary>Причины отказа.</summary>
    public enum DenyReason : byte
    {
        None = 0,
        NotEnoughMoney = 1,
        Duplicate = 2,
        InvalidScope = 3,
    }

    /// <summary>Состояние диалога сброса.</summary>
    public enum Phase : byte
    {
        /// <summary>Диалог закрыт.</summary>
        Idle = 0,
        /// <summary>Ждём цену от сервера.</summary>
        Quoting = 1,
        /// <summary>Цена получена, ждём подтверждения игрока.</summary>
        Confirming = 2,
        /// <summary>Ждём подтверждения от сервера.</summary>
        Committing = 3,
        /// <summary>Сервер отказал.</summary>
        Denied = 4,
    }

    /// <summary>Область сброса.</summary>
    public static ResetPricing.ResetScope Scope { get; private set; } = ResetPricing.ResetScope.Full;

    /// <summary>Текущая фаза диалога.</summary>
    public static Phase State { get; private set; } = Phase.Idle;

    /// <summary>Цена, названная сервером (медные монеты).</summary>
    public static long Price { get; private set; }

    /// <summary>Причина последнего отказа.</summary>
    public static DenyReason LastReason { get; private set; } = DenyReason.None;

    /// <summary>Экземпляр мода: нужен для отправки пакетов.</summary>
    public static Mod Mod { get; set; }

    /// <summary>Последний обработанный nonce по каждому игроку (сервер).</summary>
    private static readonly Dictionary<int, long> lastRequest = new();

    /// <summary>Сколько бесплатных сбросов сервер уже выдал игроку.</summary>
    private static readonly Dictionary<int, int> freeTierGranted = new();

    /// <summary>Последний nonce, применённый клиентом: защита от повторного пакета.</summary>
    private static long lastAppliedNonce;

    /// <summary>
    /// Цена сброса в медных монетах.
    /// 0 — сброс бесплатный: множитель конфига нулевой или открылся новый тир.
    /// </summary>
    public static long PriceFor(int level, int tiersUnlocked, int freeTierUsed, ResetPricing.ResetScope scope)
    {
        var cfg = RPGConfig.Instance;
        if (cfg.ResetPriceMultiplier <= 0f)
            return 0L;

        if (cfg.FreeFirstResetPerTier && freeTierUsed < tiersUnlocked)
            return 0L;

        return ResetPricing.Price(level, scope);
    }

    // ---------------- Серверная часть ----------------

    /// <summary>Клиент запросил цену. Ничего не списывается.</summary>
    public static void HandleQuote(Mod mod, int whoAmI, byte scope)
    {
        var rpg = Main.player[whoAmI].GetModPlayer<RPGPlayer>();

        if (!Enum.IsDefined(typeof(ResetPricing.ResetScope), scope))
        {
            Reply(mod, whoAmI, scope, 0L, 0L, DenyReason.InvalidScope, true);
            return;
        }

        long price = PriceFor(rpg.Level, rpg.TiersUnlocked(), FreeTierUsed(rpg), (ResetPricing.ResetScope)scope);
        Reply(mod, whoAmI, scope, price, 0L, DenyReason.None, true);
    }

    /// <summary>Игрок подтвердил сброс. Сервер проверяет цену и наличие денег ещё раз.</summary>
    public static void HandleRequest(Mod mod, int whoAmI, byte scope, long nonce)
    {
        var rpg = Main.player[whoAmI].GetModPlayer<RPGPlayer>();

        if (!Enum.IsDefined(typeof(ResetPricing.ResetScope), scope))
        {
            Reply(mod, whoAmI, scope, 0L, nonce, DenyReason.InvalidScope, false);
            return;
        }

        // Идемпотентность: повтор того же запроса не списывает деньги и не применяет сброс.
        if (lastRequest.TryGetValue(whoAmI, out long previous) && nonce <= previous)
        {
            Reply(mod, whoAmI, scope, 0L, nonce, DenyReason.Duplicate, false);
            return;
        }
        lastRequest[whoAmI] = nonce;

        long price = PriceFor(rpg.Level, rpg.TiersUnlocked(), FreeTierUsed(rpg), (ResetPricing.ResetScope)scope);
        if (price > 0 && !Main.player[whoAmI].CanAfford(price))
        {
            Reply(mod, whoAmI, scope, 0L, nonce, DenyReason.NotEnoughMoney, false);
            return;
        }

        // Бесплатный сброс засчитываем сразу, чтобы следующий запрос уже не был бесплатным.
        if (price == 0 && RPGConfig.Instance.ResetPriceMultiplier > 0f)
            freeTierGranted[whoAmI] = rpg.TiersUnlocked();

        Reply(mod, whoAmI, scope, price, nonce, DenyReason.None, false);
    }

    /// <summary>Сколько тиров уже «израсходовали» бесплатный сброс — по серверу и по присланному состоянию.</summary>
    private static int FreeTierUsed(RPGPlayer rpg)
    {
        int granted = freeTierGranted.TryGetValue(rpg.whoAmI, out int value) ? value : 0;
        return Math.Max(rpg.FreeResetTier, granted);
    }

    /// <summary>Отправляет ответ сервера. В одиночной игре ответ идёт сразу клиенту.</summary>
    private static void Reply(Mod mod, int whoAmI, byte scope, long price, long nonce, DenyReason reason, bool isQuote)
    {
        if (Main.netMode == NetmodeID.Server)
        {
            ModPacket packet = mod.GetPacket();
            packet.Write((byte)(isQuote ? MessageType.ResetQuoteReply : MessageType.ResetReply));
            packet.Write(scope);
            packet.Write(price);
            packet.Write((byte)reason);
            packet.Write(nonce);
            packet.Send(toClient: whoAmI);
            return;
        }

        if (isQuote)
            ReceiveQuote(scope, price, reason);
        else
            ReceiveReply(scope, price, reason, nonce);
    }

    // ---------------- Клиентская часть ----------------

    /// <summary>Открывает диалог сброса и спрашивает у сервера цену.</summary>
    public static void Open(ResetPricing.ResetScope scope)
    {
        if (Mod == null)
            return;

        Scope = scope;
        State = Phase.Quoting;
        Price = 0;
        LastReason = DenyReason.None;

        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            HandleQuote(Mod, Main.myPlayer, (byte)scope);
            return;
        }

        ModPacket packet = Mod.GetPacket();
        packet.Write((byte)MessageType.ResetQuote);
        packet.Write((byte)scope);
        packet.Send();
    }

    /// <summary>Игрок подтвердил сброс по показанной цене.</summary>
    public static void Confirm()
    {
        if (State != Phase.Confirming || Mod == null)
            return;

        State = Phase.Committing;
        long nonce = NextNonce();

        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            HandleRequest(Mod, Main.myPlayer, (byte)Scope, nonce);
            return;
        }

        ModPacket packet = Mod.GetPacket();
        packet.Write((byte)MessageType.ResetRequest);
        packet.Write((byte)Scope);
        packet.Write(nonce);
        packet.Send();
    }

    /// <summary>Игрок отказался от сброса.</summary>
    public static void Cancel() => State = Phase.Idle;

    /// <summary>Ответ сервера на запрос цены.</summary>
    public static void ReceiveQuote(byte scope, long price, DenyReason reason)
    {
        if (reason != DenyReason.None)
        {
            State = Phase.Denied;
            LastReason = reason;
            Price = 0;
            return;
        }

        Scope = (ResetPricing.ResetScope)scope;
        Price = price;
        State = Phase.Confirming;
    }

    /// <summary>Ответ сервера на подтверждение: клиент списывает деньги и применяет сброс.</summary>
    public static void ReceiveReply(byte scope, long price, DenyReason reason, long nonce)
    {
        // Повторный пакет с тем же nonce игнорируем: сброс нельзя применить дважды.
        if (nonce != 0)
        {
            if (nonce <= lastAppliedNonce)
                return;
            lastAppliedNonce = nonce;
        }

        if (reason != DenyReason.None)
        {
            State = Phase.Denied;
            LastReason = reason;
            Price = 0;
            return;
        }

        if (!ApplyLocally((ResetPricing.ResetScope)scope, price))
        {
            State = Phase.Denied;
            LastReason = DenyReason.NotEnoughMoney;
            Price = 0;
            return;
        }

        State = Phase.Idle;
        Price = 0;
        OnApplied?.Invoke();
    }

    /// <summary>
    /// Применяет сброс на клиенте: списывает цену и меняет состояние персонажа.
    /// Возвращает false, если денег не хватило (кошелёк изменился после подтверждения).
    /// </summary>
    public static bool ApplyLocally(ResetPricing.ResetScope scope, long price)
    {
        Player player = Main.LocalPlayer;
        var rpg = player.GetModPlayer<RPGPlayer>();

        if (price > 0 && !player.BuyItem(price))
            return false;

        if (scope == ResetPricing.ResetScope.Stats)
        {
            rpg.ResetStats();
        }
        else
        {
            bool refund = rpg.ResetTree(scope);
            if (refund && ModContent.TryFind<ModItem>("RPGMod/AwakeningStone", out var stone))
                player.QuickSpawnItem(player.GetSource_Misc("RPGModReset"), stone.Type);
        }

        // Бесплатный сброс «за новый тир» засчитываем: следующий сброс будет платным.
        rpg.FreeResetTier = rpg.TiersUnlocked();
        return true;
    }

    /// <summary>Обработчик успешного применения сброса (закрывает окно).</summary>
    public static Action OnApplied { get; set; }

    /// <summary>Следующий nonce: время старта сессии + счётчик, чтобы не повторяться между переподключениями.</summary>
    private static long nonceSeed;
    private static long nonceCounter;

    private static long NextNonce()
    {
        if (nonceSeed == 0)
            nonceSeed = DateTime.UtcNow.Ticks;
        return nonceSeed + (++nonceCounter);
    }

    /// <summary>Забывает nonce игрока.</summary>
    public static void Forget(int whoAmI)
    {
        lastRequest.Remove(whoAmI);
        freeTierGranted.Remove(whoAmI);
    }

    /// <summary>Сбрасывает состояние сервиса.</summary>
    public static void Clear()
    {
        lastRequest.Clear();
        freeTierGranted.Clear();
        lastAppliedNonce = 0;
        State = Phase.Idle;
        Price = 0;
    }
}
