using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RPGMod.Common.Systems;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace RPGMod.UI;

/// <summary>
/// Окно платного сброса. Цена показывается до подтверждения: игрок видит, сколько
/// стоит сброс, и только потом подтверждает.
/// </summary>
public class ResetWindow : UIState
{
    public const int W = 470, H = 330;

    private readonly ResetPanel panel;

    public ResetWindow()
    {
        var root = new UIElement();
        root.Width.Set(W, 0f);
        root.Height.Set(H, 0f);
        root.Left.Set(-W / 2f, 0.5f);
        root.Top.Set(110, 0f);
        Append(root);

        panel = new ResetPanel();
        root.Append(panel);
    }

    public override void OnInitialize()
    {
        ResetService.OnApplied += HandleApplied;
    }

    public override void OnDeactivate()
    {
        ResetService.OnApplied -= HandleApplied;
        ResetService.Cancel();
    }

    /// <summary>Открывает окно и сразу запрашивает цену первого варианта.</summary>
    public void Open(ResetPricing.ResetScope scope) => panel.Open(scope);

    /// <summary>Скрывает содержимое окна и отменяет незавершённый запрос.</summary>
    public void Close() => panel.Close();

    /// <summary>Сброс применён: окно закрываем, игрок возвращается к дереву.</summary>
    private void HandleApplied()
    {
        panel.Close();
        CharacterUISystem.CloseResetWindow();
    }
}

/// <summary>Содержимое окна сброса: области, цена, подтверждение.</summary>
public class ResetPanel : UIElement
{
    public const int W = ResetWindow.W, H = ResetWindow.H;

    private bool visible;
    private readonly List<(Rectangle Rect, Action Action)> clickables = new();

    public ResetPanel()
    {
        OnLeftClick += (evt, _) =>
        {
            if (!visible)
                return;

            Point mouse = evt.MousePosition.ToPoint();
            for (int i = clickables.Count - 1; i >= 0; i--)
            {
                if (!clickables[i].Rect.Contains(mouse))
                    continue;
                clickables[i].Action();
                break;
            }
        };
    }

    /// <summary>Показывает окно и запрашивает цену выбранной области.</summary>
    public void Open(ResetPricing.ResetScope scope)
    {
        visible = true;
        ResetService.Open(scope);
    }

    /// <summary>Скрывает окно и отменяет незавершённый запрос.</summary>
    public void Close()
    {
        visible = false;
        ResetService.Cancel();
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (!visible)
            return;
        if (ContainsPoint(Main.MouseScreen))
            Main.LocalPlayer.mouseInterface = true;
    }

    protected override void DrawSelf(SpriteBatch sb)
    {
        clickables.Clear();
        if (!visible)
            return;

        Rectangle r = GetDimensions().ToRectangle();
        Theme.Panel(sb, r);
        Theme.Title(sb, Language.GetTextValue("Mods.RPGMod.UI.ResetTitle"), new Vector2(r.X + 18, r.Y + 14));

        // Области сброса: полный, тиры II–III, только тир III, сброс статов.
        ResetPricing.ResetScope[] scopes =
        {
            ResetPricing.ResetScope.Full,
            ResetPricing.ResetScope.TierTwoThree,
            ResetPricing.ResetScope.TierThree,
            ResetPricing.ResetScope.Stats,
        };

        int buttonW = (r.Width - 18 * 2 - 12) / 2;
        const int buttonH = 42;
        int x = r.X + 18;
        int y = r.Y + 48;

        for (int i = 0; i < scopes.Length; i++)
        {
            int col = i % 2, row = i / 2;
            var rect = new Rectangle(x + col * (buttonW + 12), y + row * (buttonH + 8), buttonW, buttonH);
            string label = Language.GetTextValue($"Mods.RPGMod.UI.ResetScope.{ScopeKey(scopes[i])}");
            bool active = ResetService.Scope == scopes[i];
            DrawScopeButton(sb, rect, label, active);
            clickables.Add((rect, () => Open(scopes[i])));
        }

        // Блок с ценой: она показывается до подтверждения.
        int infoY = y + 2 * (buttonH + 8) + 4;
        var info = new Rectangle(r.X + 18, infoY, r.Width - 18 * 2, 58);
        UIDraw.RoundedRect(sb, info, Theme.DarkSlotBack, Theme.DarkSlotBorder, 2, radius: 8);

        string text;
        Color color;
        switch (ResetService.State)
        {
            case ResetService.Phase.Quoting:
                text = Language.GetTextValue("Mods.RPGMod.UI.ResetWaiting");
                color = Theme.TextSecondary;
                break;
            case ResetService.Phase.Committing:
                text = Language.GetTextValue("Mods.RPGMod.UI.ResetWaiting");
                color = Theme.TextSecondary;
                break;
            case ResetService.Phase.Denied:
                text = Language.GetTextValue($"Mods.RPGMod.UI.ResetDenied.{ReasonKey(ResetService.LastReason)}");
                color = new Color(255, 120, 120);
                break;
            default:
                text = ResetService.Price > 0
                    ? Language.GetTextValue("Mods.RPGMod.UI.ResetPrice", FormatCoins(ResetService.Price))
                    : Language.GetTextValue("Mods.RPGMod.UI.ResetFree");
                color = ResetService.Price > 0 ? Theme.Accent : Theme.Confirm;
                break;
        }
        UIDraw.Text(sb, text, new Vector2(info.X + 12, info.Y + 10), color, 0.85f);

        // Подтверждение и отмена.
        int actionW = (info.Width - 12) / 2;
        var confirmRect = new Rectangle(info.X, info.Bottom + 10, actionW, 38);
        var cancelRect = new Rectangle(info.X + actionW + 12, info.Bottom + 10, actionW, 38);

        bool canConfirm = ResetService.State == ResetService.Phase.Confirming;
        DrawActionButton(sb, confirmRect, Language.GetTextValue("Mods.RPGMod.UI.ResetConfirm"), canConfirm, Theme.Confirm);
        if (canConfirm)
            clickables.Add((confirmRect, ResetService.Confirm));

        DrawActionButton(sb, cancelRect, Language.GetTextValue("Mods.RPGMod.UI.ResetCancel"), true, new Color(150, 60, 60));
        clickables.Add((cancelRect, ResetService.Cancel));
    }

    /// <summary>Кнопка области сброса: подсвечивается, если область выбрана.</summary>
    private static void DrawScopeButton(SpriteBatch sb, Rectangle rect, string label, bool active)
    {
        UIDraw.RoundedRect(sb, rect, active ? Theme.Confirm * 0.9f : Theme.DarkSlotBack,
            active ? Theme.Accent : Theme.DarkSlotBorder, 2, radius: 8);
        UIDraw.TextCentered(sb, label, rect.Center, active ? Color.White : Theme.TextSecondary, 0.8f);
    }

    private static void DrawActionButton(SpriteBatch sb, Rectangle rect, string label, bool enabled, Color fill)
    {
        float opacity = enabled ? 1f : 0.45f;
        UIDraw.RoundedRect(sb, rect, fill * opacity, Theme.SlotBorder * opacity, 2, radius: 8);
        UIDraw.TextCentered(sb, label, rect.Center, Color.White * opacity, 0.85f);
    }

    /// <summary>1461418 → «146 зол. 14 сер. 18 мед.»</summary>
    public static string FormatCoins(long copper)
    {
        long gold = copper / 10000;
        long silver = copper / 100 % 100;
        long rest = copper % 100;
        return Language.GetTextValue("Mods.RPGMod.UI.ResetCoins", gold, silver, rest);
    }

    private static string ScopeKey(ResetPricing.ResetScope scope) => scope switch
    {
        ResetPricing.ResetScope.Full => "Full",
        ResetPricing.ResetScope.TierTwoThree => "TierTwoThree",
        ResetPricing.ResetScope.TierThree => "TierThree",
        _ => "Stats",
    };

    private static string ReasonKey(ResetService.DenyReason reason) => reason switch
    {
        ResetService.DenyReason.NotEnoughMoney => "NotEnoughMoney",
        ResetService.DenyReason.Duplicate => "Duplicate",
        _ => "InvalidScope",
    };
}
