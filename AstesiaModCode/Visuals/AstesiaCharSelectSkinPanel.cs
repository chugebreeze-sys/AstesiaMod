using AstesiaMod.AstesiaModCode.Config;
using BaseLib.Config;
using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace AstesiaMod.AstesiaModCode.Visuals;

/// <summary>
/// Interactive outfit selector and live Spine 4.2 preview panel docked cleanly above InfoPanel on NCharacterSelectScreen.
/// Holds a native Godot PanelContainer rather than subclassing Node/PanelContainer so it never depends on custom Godot C# script registration.
/// Purely client-side cosmetic UI.
/// </summary>
public sealed class AstesiaCharSelectSkinPanel
{
    private static readonly (AstesiaSkin Skin, string LocSuffix)[] SkinOptions =
    [
        (AstesiaSkin.Default, "Default"),
        (AstesiaSkin.XunYao, "XunYao"),
        (AstesiaSkin.DianTang, "DianTang"),
        (AstesiaSkin.QiGong, "QiGong")
    ];

    private readonly Dictionary<AstesiaSkin, Button> _skinButtons = new();
    private readonly Node2D _previewSpine;
    private readonly Button _unleashToggleButton;
    private readonly Label _unleashHintLabel;
    private int _previewCycleIndex;

    public PanelContainer Root { get; }

    public bool IsValid => GodotObject.IsInstanceValid(Root);

    public AstesiaCharSelectSkinPanel()
    {
        // Dock at top-right below BlitzInfoButton/DreadInfoButton (y=16..80) and ActDropdown (y=34..64),
        // keeping clear of top-left RemotePlayerContainer / UnderConstruction badges and left InfoPanel.
        Root = new PanelContainer
        {
            Name = "AstesiaCharSelectSkinPanel",
            ZIndex = 10,
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Stop,
            AnchorLeft = 1.0f,
            AnchorTop = 0.0f,
            AnchorRight = 1.0f,
            AnchorBottom = 0.0f,
            GrowHorizontal = Control.GrowDirection.Begin,
            GrowVertical = Control.GrowDirection.End,
            OffsetLeft = -524f,
            OffsetTop = 94f,
            OffsetRight = -24f,
            OffsetBottom = 382f
        };

        StyleBoxFlat panelStyle = new()
        {
            BgColor = new Color("0A132EE0"),
            BorderColor = new Color("DFB85ACC"),
            BorderWidthLeft = 2,
            BorderWidthTop = 2,
            BorderWidthRight = 2,
            BorderWidthBottom = 2,
            CornerRadiusTopLeft = 10,
            CornerRadiusTopRight = 10,
            CornerRadiusBottomLeft = 10,
            CornerRadiusBottomRight = 10,
            ContentMarginLeft = 12,
            ContentMarginTop = 10,
            ContentMarginRight = 12,
            ContentMarginBottom = 10
        };
        Root.AddThemeStyleboxOverride("panel", panelStyle);

        VBoxContainer mainCol = new();
        mainCol.AddThemeConstantOverride("separation", 8);
        Root.AddChild(mainCol);

        HBoxContainer rootRow = new();
        rootRow.AddThemeConstantOverride("separation", 12);
        mainCol.AddChild(rootRow);

        // Left: Framed clickable live Spine 4.2 preview box
        PanelContainer previewFrame = new()
        {
            CustomMinimumSize = new Vector2(182f, 182f),
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        StyleBoxFlat previewBg = new()
        {
            BgColor = new Color("070D22EE"),
            BorderColor = new Color("5C84D6AA"),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 8,
            CornerRadiusTopRight = 8,
            CornerRadiusBottomLeft = 8,
            CornerRadiusBottomRight = 8
        };
        previewFrame.AddThemeStyleboxOverride("panel", previewBg);
        rootRow.AddChild(previewFrame);

        Control previewCanvas = new()
        {
            CustomMinimumSize = new Vector2(180f, 180f),
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        previewFrame.AddChild(previewCanvas);

        _previewSpine = AstesiaSkinVisuals.CreateSpineSpriteNode(
            AstesiaModConfig.SelectedSkin,
            isBuild: false,
            scale: 0.36f,
            position: new Vector2(84f, 164f));
        previewCanvas.AddChild(_previewSpine);
        AstesiaSkinVisuals.RegisterPreviewSpine(_previewSpine);

        Button previewClickOverlay = new()
        {
            Flat = true,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
            TooltipText = LocText("ASTESIAMOD-CHAR_SELECT_OUTFIT.hint", "Click sprite to preview")
        };
        previewClickOverlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        previewClickOverlay.Pressed += OnPreviewClicked;
        previewFrame.AddChild(previewClickOverlay);

        // Right: Header + 4 outfit switcher buttons
        VBoxContainer rightCol = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        rightCol.AddThemeConstantOverride("separation", 6);
        rootRow.AddChild(rightCol);

        HBoxContainer headerRow = new();
        rightCol.AddChild(headerRow);

        Label titleLbl = new()
        {
            Text = LocText("ASTESIAMOD-CHAR_SELECT_OUTFIT.title", "Astesia Outfits"),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        ApplyStsFont(titleLbl, FontType.Bold, 20);
        titleLbl.AddThemeColorOverride("font_color", new Color("F2CC6BFF"));
        headerRow.AddChild(titleLbl);

        Label hintLbl = new()
        {
            Text = LocText("ASTESIAMOD-CHAR_SELECT_OUTFIT.hint", "Click sprite to preview"),
            VerticalAlignment = VerticalAlignment.Center
        };
        ApplyStsFont(hintLbl, FontType.Regular, 14);
        hintLbl.AddThemeColorOverride("font_color", new Color("9EC2FFCC"));
        headerRow.AddChild(hintLbl);

        foreach ((AstesiaSkin skin, string locSuffix) in SkinOptions)
        {
            Button btn = new()
            {
                Text = LocText($"ASTESIAMOD-SELECTED_SKIN.{locSuffix}", locSuffix),
                CustomMinimumSize = new Vector2(0f, 34f),
                Alignment = HorizontalAlignment.Left,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand
            };
            ApplyStsFont(btn, FontType.Regular, 16);
            btn.Pressed += () => SelectSkin(skin);
            rightCol.AddChild(btn);
            _skinButtons[skin] = btn;
        }

        // Divider + "Unleash True Starry Sky" balance mode toggle bar
        ColorRect divider = new()
        {
            CustomMinimumSize = new Vector2(0f, 1f),
            Color = new Color("DFB85A55"),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        mainCol.AddChild(divider);

        VBoxContainer modeBox = new();
        modeBox.AddThemeConstantOverride("separation", 4);
        mainCol.AddChild(modeBox);

        _unleashToggleButton = new Button
        {
            CustomMinimumSize = new Vector2(0f, 36f),
            Alignment = HorizontalAlignment.Center,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand
        };
        ApplyStsFont(_unleashToggleButton, FontType.Bold, 16);
        _unleashToggleButton.Pressed += OnUnleashToggleClicked;
        modeBox.AddChild(_unleashToggleButton);

        _unleashHintLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        ApplyStsFont(_unleashHintLabel, FontType.Regular, 13);
        modeBox.AddChild(_unleashHintLabel);

        AstesiaSkinVisuals.RegisterCharSelectPanel(this);
        AstesiaBalanceMode.ModeChanged += OnBalanceModeChanged;
        Root.TreeExiting += () => AstesiaBalanceMode.ModeChanged -= OnBalanceModeChanged;
        SyncSelectionState();
    }

    public void SetVisible(bool visible)
    {
        if (IsValid)
        {
            Root.Visible = visible;
        }
    }

    public void StartPreviewIdle()
    {
        if (!GodotObject.IsInstanceValid(_previewSpine) || _previewSpine.GetClass() != MegaSprite.spineClassName)
        {
            return;
        }

        MegaSprite mega = new(_previewSpine);
        if (mega.IsAnimationStateReady())
        {
            mega.GetAnimationState().SetAnimation("Idle", loop: true);
        }
        else if (IsValid && Root.IsInsideTree())
        {
            Root.RunWhenSpineReady(mega, state => state.SetAnimation("Idle", loop: true));
        }
    }

    public void SyncSelectionState()
    {
        AstesiaSkin current = AstesiaModConfig.SelectedSkin;
        foreach ((AstesiaSkin skin, Button btn) in _skinButtons)
        {
            if (!GodotObject.IsInstanceValid(btn))
            {
                continue;
            }
            bool active = skin == current;
            int borderWidth = active ? 2 : 1;
            StyleBoxFlat normalStyle = CreateButtonStyle(
                active ? "21469AE8" : "121D42C8",
                active ? "F4CC64FF" : "4768B288",
                borderWidth);
            StyleBoxFlat hoverStyle = CreateButtonStyle(
                active ? "2A56B8F2" : "1A2A5CE0",
                active ? "FFE08AFF" : "7FA2E8CC",
                borderWidth);
            btn.AddThemeStyleboxOverride("normal", normalStyle);
            btn.AddThemeStyleboxOverride("hover", hoverStyle);
            btn.AddThemeStyleboxOverride("pressed", hoverStyle);
            btn.AddThemeStyleboxOverride("focus", normalStyle);
            btn.AddThemeColorOverride("font_color", active ? new Color("FFF4CCFF") : new Color("C9DAFFFF"));
            btn.AddThemeColorOverride("font_hover_color", Colors.White);
        }

        SyncBalanceModeState();
    }

    public void SyncBalanceModeState()
    {
        if (!GodotObject.IsInstanceValid(_unleashToggleButton) || !GodotObject.IsInstanceValid(_unleashHintLabel))
        {
            return;
        }

        bool unleashed = AstesiaBalanceMode.IsUnleashed;
        _unleashToggleButton.Text = unleashed
            ? LocText("ASTESIAMOD-CHAR_SELECT_UNLEASH.on", "✦ 解放真实星空：已开启（未削弱版）")
            : LocText("ASTESIAMOD-CHAR_SELECT_UNLEASH.off", "☆ 解放真实星空：关闭（平衡模式）");
        _unleashToggleButton.TooltipText = unleashed
            ? LocText("ASTESIAMOD-CHAR_SELECT_UNLEASH.tooltip_on", "当前为未削弱的原始星极（80 生命、原版星兆与无限星轨）。点击切回平衡模式。")
            : LocText("ASTESIAMOD-CHAR_SELECT_UNLEASH.tooltip_off", "当前为进阶平衡数值（72 生命，适配原版队友）。点击解放原始未削弱星极！");

        _unleashHintLabel.Text = unleashed
            ? LocText("ASTESIAMOD-CHAR_SELECT_UNLEASH.hint_on", "全盛星空已解放 · 80 生命 / 原版强力数值")
            : LocText("ASTESIAMOD-CHAR_SELECT_UNLEASH.hint_off", "平衡模式生效中 · 72 生命 / 对齐原版角色强度");

        StyleBoxFlat normalStyle = CreateButtonStyle(
            unleashed ? "3B1E6EE8" : "101D3ED8",
            unleashed ? "FFD86BFF" : "587CC899",
            unleashed ? 2 : 1);
        StyleBoxFlat hoverStyle = CreateButtonStyle(
            unleashed ? "4E298EF4" : "1A2E62E8",
            unleashed ? "FFEEA3FF" : "8BB2FFFF",
            unleashed ? 2 : 1);
        _unleashToggleButton.AddThemeStyleboxOverride("normal", normalStyle);
        _unleashToggleButton.AddThemeStyleboxOverride("hover", hoverStyle);
        _unleashToggleButton.AddThemeStyleboxOverride("pressed", hoverStyle);
        _unleashToggleButton.AddThemeStyleboxOverride("focus", normalStyle);
        _unleashToggleButton.AddThemeColorOverride("font_color", unleashed ? new Color("FFF3B8FF") : new Color("BFD8FFFF"));
        _unleashToggleButton.AddThemeColorOverride("font_hover_color", Colors.White);
        _unleashHintLabel.AddThemeColorOverride("font_color", unleashed ? new Color("F5D67BFF") : new Color("9EC2FFCC"));
    }

    private void OnBalanceModeChanged()
    {
        if (IsValid)
        {
            SyncBalanceModeState();
        }
    }

    private void OnUnleashToggleClicked()
    {
        bool nextState = !AstesiaBalanceMode.IsUnleashed;
        AstesiaBalanceMode.SetLocalToggle(nextState);
        PlayPreviewAnimation(nextState ? "Start" : "Attack");
    }

    private void SelectSkin(AstesiaSkin skin)
    {
        if (AstesiaModConfig.SelectedSkin != skin)
        {
            AstesiaModConfig.SelectedSkin = skin;
            ModConfig.SaveDebounced<AstesiaModConfig>(200);
            AstesiaSkinVisuals.RefreshAllActiveVisuals();
        }
        PlayPreviewAnimation("Start");
    }

    private void OnPreviewClicked()
    {
        string anim = (_previewCycleIndex++ % 2 == 0) ? "Attack" : "Start";
        PlayPreviewAnimation(anim);
    }

    private void PlayPreviewAnimation(string animName)
    {
        if (!GodotObject.IsInstanceValid(_previewSpine)
            || _previewSpine.GetClass() != MegaSprite.spineClassName)
        {
            return;
        }

        MegaSprite mega = new(_previewSpine);
        Action<MegaAnimationState> play = state =>
        {
            state.SetAnimation(animName, loop: false);
            state.AddAnimation("Idle", 0f, loop: true);
        };

        if (mega.IsAnimationStateReady())
        {
            play(mega.GetAnimationState());
        }
        else if (IsValid && Root.IsInsideTree())
        {
            Root.RunWhenSpineReady(mega, play);
        }
    }

    private static void ApplyStsFont(Control control, FontType fontType, int fontSize)
    {
        string path = fontType == FontType.Bold
            ? "res://themes/kreon_bold_shared.tres"
            : "res://themes/kreon_regular_shared.tres";
        if (ResourceLoader.Exists(path))
        {
            Font? font = ResourceLoader.Load<Font>(path);
            if (font != null)
            {
                control.AddThemeFontOverride("font", font);
            }
        }
        control.ApplyLocaleFontSubstitution(fontType, "font");
        control.AddThemeFontSizeOverride("font_size", fontSize);
    }

    private static StyleBoxFlat CreateButtonStyle(string bgHex, string borderHex, int borderWidth)
    {
        return new StyleBoxFlat
        {
            BgColor = new Color(bgHex),
            BorderColor = new Color(borderHex),
            BorderWidthLeft = borderWidth,
            BorderWidthTop = borderWidth,
            BorderWidthRight = borderWidth,
            BorderWidthBottom = borderWidth,
            CornerRadiusTopLeft = 6,
            CornerRadiusTopRight = 6,
            CornerRadiusBottomLeft = 6,
            CornerRadiusBottomRight = 6,
            ContentMarginLeft = 10,
            ContentMarginRight = 10,
            ContentMarginTop = 3,
            ContentMarginBottom = 3
        };
    }

    private static string LocText(string key, string fallback)
    {
        return LocString.GetIfExists("settings_ui", key)?.GetFormattedText() ?? fallback;
    }
}
