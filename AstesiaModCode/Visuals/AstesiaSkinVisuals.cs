using System.Runtime.CompilerServices;
using AstesiaMod.AstesiaModCode.Config;
using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace AstesiaMod.AstesiaModCode.Visuals;

/// <summary>
/// Manages Astesia's native Spine 4.2.43 skeleton resources, live outfit swapping,
/// combat/dorm SpineSprite instantiation, and character-select backgrounds.
/// Strictly presentation-only; zero interaction with gameplay logic or RNG.
/// </summary>
public static class AstesiaSkinVisuals
{
    private enum SpineUsage
    {
        Combat,
        RestSite,
        Merchant,
        FakeMerchant,
        Preview
    }

    private sealed class ActiveSpineEntry(
        WeakReference<Node2D> spriteRef,
        SpineUsage usage,
        ulong? ownerNetId,
        bool isLocalPlayer,
        AstesiaSkin currentSkin)
    {
        public WeakReference<Node2D> SpriteRef { get; } = spriteRef;
        public SpineUsage Usage { get; set; } = usage;
        public ulong? OwnerNetId { get; set; } = ownerNetId;
        public bool IsLocalPlayer { get; set; } = isLocalPlayer;
        public AstesiaSkin CurrentSkin { get; set; } = currentSkin;
    }

    private static readonly Dictionary<(AstesiaSkin Skin, bool IsBuild), GodotObject> SkeletonDataCache = new();
    private static readonly Dictionary<AstesiaSkin, Texture2D> SelectBgTextureCache = new();
    private static readonly List<ActiveSpineEntry> ActiveSpines = [];
    private static readonly ConditionalWeakTable<Node2D, ActiveSpineEntry> SpineEntriesBySprite = new();
    private static readonly Stack<Player?> VisualsOwnerStack = new();
    private static readonly List<WeakReference<TextureRect>> ActiveSelectBgs = [];
    private static readonly List<WeakReference<AstesiaCharSelectSkinPanel>> ActiveCharSelectPanels = [];
    private static readonly Dictionary<Node2D, Tween> ActiveHitTweens = new();

    private static List<Node2D>? _capturedCombatSpines;

    private static readonly StringName LoadFromAtlasFileMethod = "load_from_atlas_file";
    private static readonly StringName LoadFromFileMethod = "load_from_file";
    private static readonly StringName SetAtlasResMethod = "set_atlas_res";
    private static readonly StringName SetSkeletonFileResMethod = "set_skeleton_file_res";
    private static readonly StringName SetDefaultMixMethod = "set_default_mix";
    private static readonly StringName UpdateSkeletonDataMethod = "update_skeleton_data";
    private static readonly StringName IsSkeletonDataLoadedMethod = "is_skeleton_data_loaded";
    private static readonly StringName SetSkeletonDataResMethod = "set_skeleton_data_res";

    public static (string Folder, string Prefix) GetSpineAssetInfo(AstesiaSkin skin, bool isBuild)
    {
        string skinFolder = skin switch
        {
            AstesiaSkin.XunYao => "xunyao",
            AstesiaSkin.DianTang => "diantang",
            AstesiaSkin.QiGong => "qigong",
            _ => "default"
        };

        string frontPrefix = skin switch
        {
            AstesiaSkin.XunYao => "char_274_astesi_epoque_5",
            AstesiaSkin.DianTang => "char_274_astesi_shining_1",
            AstesiaSkin.QiGong => "char_274_astesi_epoque_23",
            _ => "char_274_astesi"
        };

        if (isBuild)
        {
            return ($"{MainFile.ResPath}/spine/{skinFolder}/build", $"build_{frontPrefix}");
        }

        return ($"{MainFile.ResPath}/spine/{skinFolder}/front", frontPrefix);
    }

    public static GodotObject? GetOrLoadSkeletonData(AstesiaSkin skin, bool isBuild)
    {
        if (SkeletonDataCache.TryGetValue((skin, isBuild), out GodotObject? cached)
            && GodotObject.IsInstanceValid(cached))
        {
            return cached;
        }

        (string folder, string prefix) = GetSpineAssetInfo(skin, isBuild);
        string atlasPath = $"{folder}/{prefix}.atlas";
        string skelPath = $"{folder}/{prefix}.skel";

        GodotObject? atlasRes = ClassDB.Instantiate("SpineAtlasResource").AsGodotObject();
        GodotObject? skelFileRes = ClassDB.Instantiate("SpineSkeletonFileResource").AsGodotObject();
        GodotObject? dataRes = ClassDB.Instantiate("SpineSkeletonDataResource").AsGodotObject();

        if (atlasRes == null || skelFileRes == null || dataRes == null)
        {
            MainFile.Logger.Error("Failed to instantiate Spine 4.2 GDExtension resource classes (SpineAtlasResource / SpineSkeletonFileResource / SpineSkeletonDataResource).");
            return null;
        }

        Error atlasErr = atlasRes.Call(LoadFromAtlasFileMethod, atlasPath).As<Error>();
        if (atlasErr != Error.Ok)
        {
            MainFile.Logger.Error($"SpineAtlasResource.load_from_atlas_file failed ({atlasErr}): {atlasPath}");
            return null;
        }

        Error skelErr = skelFileRes.Call(LoadFromFileMethod, skelPath).As<Error>();
        if (skelErr != Error.Ok)
        {
            MainFile.Logger.Error($"SpineSkeletonFileResource.load_from_file failed ({skelErr}): {skelPath}");
            return null;
        }

        dataRes.Call(SetAtlasResMethod, atlasRes);
        dataRes.Call(SetSkeletonFileResMethod, skelFileRes);
        dataRes.Call(SetDefaultMixMethod, 0.14f);
        dataRes.Call(UpdateSkeletonDataMethod);

        bool loaded = dataRes.Call(IsSkeletonDataLoadedMethod).AsBool();
        if (!loaded)
        {
            MainFile.Logger.Error($"SpineSkeletonDataResource failed to load skeleton data: {skelPath}");
            return null;
        }

        SkeletonDataCache[(skin, isBuild)] = dataRes;
        return dataRes;
    }

    public static Node2D CreateSpineSpriteNode(AstesiaSkin skin, bool isBuild, float scale, Vector2 position)
    {
        Node2D? sprite = ClassDB.Instantiate("SpineSprite").As<Node2D>();
        if (sprite == null)
        {
            MainFile.Logger.Error("ClassDB.Instantiate(\"SpineSprite\") returned null.");
            return new Node2D { Name = "FallbackVisuals" };
        }

        sprite.Position = position;
        sprite.Scale = new Vector2(scale, scale);

        GodotObject? dataRes = GetOrLoadSkeletonData(skin, isBuild);
        if (dataRes != null)
        {
            sprite.Call(SetSkeletonDataResMethod, dataRes);
        }

        if (!isBuild)
        {
            AttachStartSkipHook(sprite);
        }

        return sprite;
    }

    public static void PushVisualsOwner(Player? player)
    {
        VisualsOwnerStack.Push(player);
    }

    public static void PopVisualsOwner()
    {
        if (VisualsOwnerStack.Count > 0)
        {
            VisualsOwnerStack.Pop();
        }
    }

    public static void BeginCapturedCombatSpines()
    {
        _capturedCombatSpines = [];
    }

    public static List<Node2D> EndCapturedCombatSpines()
    {
        List<Node2D> captured = _capturedCombatSpines ?? [];
        _capturedCombatSpines = null;
        return captured;
    }

    public static AstesiaSkin ResolveSkinForPlayer(Player? player)
    {
        if (player == null || LocalContext.IsMe(player))
        {
            return AstesiaModConfig.SelectedSkin;
        }

        return AstesiaMultiplayerSkinSync.TryGetRemoteSkin(player.NetId, out AstesiaSkin synced)
            ? synced
            : AstesiaSkin.Default;
    }

    private static AstesiaSkin ResolveSkinForOwner(ulong? ownerNetId, bool isLocalPlayer)
    {
        if (isLocalPlayer || !ownerNetId.HasValue)
        {
            return AstesiaModConfig.SelectedSkin;
        }

        return AstesiaMultiplayerSkinSync.TryGetRemoteSkin(ownerNetId.Value, out AstesiaSkin synced)
            ? synced
            : AstesiaSkin.Default;
    }

    public static NCreatureVisuals CreateCombatVisuals()
    {
        Player? owner = VisualsOwnerStack.Count > 0 ? VisualsOwnerStack.Peek() : null;
        bool isLocal = owner == null || LocalContext.IsMe(owner);
        ulong? ownerNetId = owner?.NetId;
        AstesiaSkin skin = ResolveSkinForOwner(ownerNetId, isLocal);

        NCreatureVisuals visualsNode = new()
        {
            Name = "AstesiaVisuals"
        };

        Control formVfx = new()
        {
            Size = Vector2.Zero,
            Position = Vector2.Zero,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        visualsNode.AddUnique(formVfx, "FormVfx");

        Control bounds = new()
        {
            Size = new Vector2(240f, 310f),
            Position = new Vector2(-120f, -310f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        visualsNode.AddUnique(bounds, "Bounds");

        Node2D visuals = CreateSpineSpriteNode(skin, isBuild: false, scale: 0.68f, position: Vector2.Zero);
        visualsNode.AddUnique(visuals, "Visuals");

        Marker2D centerPos = new()
        {
            Position = new Vector2(0f, -155f)
        };
        visualsNode.AddUnique(centerPos, "CenterPos");

        Marker2D intentPos = new()
        {
            Position = new Vector2(0f, -355f)
        };
        visualsNode.AddUnique(intentPos, "IntentPos");

        Marker2D orbPos = new()
        {
            Position = new Vector2(0f, -190f)
        };
        visualsNode.AddUnique(orbPos, "OrbPos");

        Marker2D talkPos = new()
        {
            Position = new Vector2(45f, -230f)
        };
        visualsNode.AddUnique(talkPos, "TalkPos");

        AstesiaStarOrbitVfx.AttachToCombatVisuals(visualsNode);
        RegisterSpine(visuals, SpineUsage.Combat, ownerNetId, isLocal, skin);
        _capturedCombatSpines?.Add(visuals);
        return visualsNode;
    }

    public static void AttachRestSiteSpine(NRestSiteCharacter restChar)
    {
        if (HasChildSpineSprite(restChar))
        {
            return;
        }

        Player? owner = restChar.Player;
        bool isLocal = owner == null || LocalContext.IsMe(owner);
        ulong? ownerNetId = owner?.NetId;
        AstesiaSkin skin = ResolveSkinForOwner(ownerNetId, isLocal);

        Node2D sprite = CreateSpineSpriteNode(
            skin,
            isBuild: true,
            scale: 0.62f,
            position: new Vector2(0f, 6f));
        sprite.Name = "AstesiaRestSpine";
        restChar.AddChild(sprite);
        restChar.MoveChild(sprite, 0);
        RegisterSpine(sprite, SpineUsage.RestSite, ownerNetId, isLocal, skin);
    }

    public static void AttachMerchantSpine(NMerchantCharacter merchantChar)
    {
        Node? anchor = merchantChar.GetNodeOrNull("AstesiaMerchantAnchor");
        if (anchor != null)
        {
            merchantChar.RemoveChild(anchor);
            anchor.QueueFree();
        }
        else if (HasChildSpineSprite(merchantChar))
        {
            return;
        }

        AstesiaSkin initialSkin = AstesiaSkin.Default;
        Node2D sprite = CreateSpineSpriteNode(
            initialSkin,
            isBuild: true,
            scale: 0.62f,
            position: Vector2.Zero);
        sprite.Name = "AstesiaMerchantSpine";
        merchantChar.AddChild(sprite);
        merchantChar.MoveChild(sprite, 0);
        RegisterSpine(sprite, SpineUsage.Merchant, ownerNetId: null, isLocalPlayer: false, initialSkin);
    }

    public static void BindMerchantSpineOwner(NMerchantCharacter merchantChar, Player owner)
    {
        if (merchantChar == null || !GodotObject.IsInstanceValid(merchantChar))
        {
            return;
        }

        Node2D? sprite = merchantChar.GetNodeOrNull<Node2D>("AstesiaMerchantSpine");
        if (sprite == null)
        {
            foreach (Node child in merchantChar.GetChildren())
            {
                if (child is Node2D node2d && child.GetClass() == MegaSprite.spineClassName)
                {
                    sprite = node2d;
                    break;
                }
            }
        }

        BindSpineOwnerAndApply(sprite, SpineUsage.Merchant, owner);
    }

    public static void BindCombatSpineOwner(Node2D sprite, Player owner, bool isFakeMerchant = false)
    {
        BindSpineOwnerAndApply(sprite, isFakeMerchant ? SpineUsage.FakeMerchant : SpineUsage.Combat, owner);
    }

    private static void BindSpineOwnerAndApply(Node2D? sprite, SpineUsage usage, Player? owner)
    {
        if (sprite == null || !GodotObject.IsInstanceValid(sprite))
        {
            return;
        }

        bool isLocal = owner == null || LocalContext.IsMe(owner);
        ulong? ownerNetId = owner?.NetId;
        AstesiaSkin targetSkin = ResolveSkinForOwner(ownerNetId, isLocal);

        if (!SpineEntriesBySprite.TryGetValue(sprite, out ActiveSpineEntry? entry))
        {
            entry = RegisterSpine(sprite, usage, ownerNetId, isLocal, (AstesiaSkin)(-1));
        }
        else
        {
            entry.Usage = usage;
            entry.OwnerNetId = ownerNetId;
            entry.IsLocalPlayer = isLocal;
        }

        ApplySkinToEntry(entry, sprite, targetSkin);
    }

    public static void PlayHitFeedbackTween(NCreature creature)
    {
        Node2D? body = creature.Visuals?.Body;
        if (body == null || !GodotObject.IsInstanceValid(body))
        {
            return;
        }

        if (ActiveHitTweens.TryGetValue(body, out Tween? oldTween) && GodotObject.IsInstanceValid(oldTween))
        {
            oldTween.Kill();
        }

        body.Position = new Vector2(-14f, 0f);
        body.Modulate = new Color(1.35f, 0.72f, 0.72f, 1f);

        Tween tween = body.CreateTween();
        tween.SetParallel(true);
        tween.TweenProperty(body, "position", Vector2.Zero, 0.20)
            .SetEase(Tween.EaseType.Out)
            .SetTrans(Tween.TransitionType.Cubic);
        tween.TweenProperty(body, "modulate", Colors.White, 0.22)
            .SetEase(Tween.EaseType.Out);
        tween.Finished += () => ActiveHitTweens.Remove(body);
        ActiveHitTweens[body] = tween;
    }

    public static void ApplySelectBgVisuals(Control bgRoot)
    {
        TextureRect? bgRect = bgRoot.GetNodeOrNull<TextureRect>("Background");
        if (bgRect == null)
        {
            return;
        }

        Texture2D? tex = GetSelectBgTexture(AstesiaModConfig.SelectedSkin);
        if (tex != null)
        {
            bgRect.Texture = tex;
        }
        RegisterSelectBg(bgRect);
    }

    public static void RegisterPreviewSpine(Node2D sprite)
    {
        RegisterSpine(
            sprite,
            SpineUsage.Preview,
            ownerNetId: null,
            isLocalPlayer: true,
            currentSkin: AstesiaModConfig.SelectedSkin);
    }

    public static void RegisterCharSelectPanel(AstesiaCharSelectSkinPanel panel)
    {
        for (int i = ActiveCharSelectPanels.Count - 1; i >= 0; i--)
        {
            if (!ActiveCharSelectPanels[i].TryGetTarget(out AstesiaCharSelectSkinPanel? existing)
                || !existing.IsValid)
            {
                ActiveCharSelectPanels.RemoveAt(i);
                continue;
            }
            if (ReferenceEquals(existing, panel))
            {
                return;
            }
        }
        ActiveCharSelectPanels.Add(new WeakReference<AstesiaCharSelectSkinPanel>(panel));
    }

    public static void RefreshAllActiveVisuals()
    {
        RefreshLocalPlayerVisuals();
        AstesiaMultiplayerSkinSync.BroadcastLocalSkinIfChanged();
    }

    public static void RefreshLocalPlayerVisuals()
    {
        AstesiaSkin skin = AstesiaModConfig.SelectedSkin;

        for (int i = ActiveSpines.Count - 1; i >= 0; i--)
        {
            if (!ActiveSpines[i].SpriteRef.TryGetTarget(out Node2D? sprite)
                || !GodotObject.IsInstanceValid(sprite))
            {
                ActiveSpines.RemoveAt(i);
                continue;
            }

            ActiveSpineEntry entry = ActiveSpines[i];
            if (!entry.IsLocalPlayer)
            {
                continue;
            }

            ApplySkinToEntry(entry, sprite, skin);
        }

        Texture2D? bgTex = GetSelectBgTexture(skin);
        for (int i = ActiveSelectBgs.Count - 1; i >= 0; i--)
        {
            if (!ActiveSelectBgs[i].TryGetTarget(out TextureRect? rect)
                || !GodotObject.IsInstanceValid(rect))
            {
                ActiveSelectBgs.RemoveAt(i);
                continue;
            }

            if (bgTex != null)
            {
                rect.Texture = bgTex;
            }
        }

        for (int i = ActiveCharSelectPanels.Count - 1; i >= 0; i--)
        {
            if (!ActiveCharSelectPanels[i].TryGetTarget(out AstesiaCharSelectSkinPanel? panel)
                || !panel.IsValid)
            {
                ActiveCharSelectPanels.RemoveAt(i);
                continue;
            }

            panel.SyncSelectionState();
        }
    }

    public static void RefreshVisualsForPlayer(ulong playerNetId)
    {
        AstesiaSkin targetSkin = ResolveSkinForOwner(playerNetId, isLocalPlayer: false);

        for (int i = ActiveSpines.Count - 1; i >= 0; i--)
        {
            if (!ActiveSpines[i].SpriteRef.TryGetTarget(out Node2D? sprite)
                || !GodotObject.IsInstanceValid(sprite))
            {
                ActiveSpines.RemoveAt(i);
                continue;
            }

            ActiveSpineEntry entry = ActiveSpines[i];
            if (entry.IsLocalPlayer || entry.OwnerNetId != playerNetId)
            {
                continue;
            }

            ApplySkinToEntry(entry, sprite, targetSkin);
        }
    }

    private static void ApplySkinToEntry(ActiveSpineEntry entry, Node2D sprite, AstesiaSkin targetSkin)
    {
        if (entry.CurrentSkin == targetSkin)
        {
            return;
        }

        bool isBuild = entry.Usage is SpineUsage.RestSite or SpineUsage.Merchant;
        GodotObject? dataRes = GetOrLoadSkeletonData(targetSkin, isBuild);
        if (dataRes == null || sprite.GetClass() != MegaSprite.spineClassName)
        {
            return;
        }

        sprite.Call(SetSkeletonDataResMethod, dataRes);
        entry.CurrentSkin = targetSkin;

        (string targetAnim, bool loop) = entry.Usage switch
        {
            SpineUsage.RestSite => ("overgrowth_loop", true),
            SpineUsage.Merchant => ("relaxed_loop", true),
            SpineUsage.Combat => IsCreatureDead(sprite) ? ("Die", false) : ("Idle", true),
            _ => ("Idle", true)
        };
        ApplyAnimationWhenReady(sprite, targetAnim, loop);
    }

    private static bool IsCreatureDead(Node2D sprite)
    {
        Node? cur = sprite.GetParent();
        while (cur != null)
        {
            if (cur is NCreature creature)
            {
                return creature.Entity?.IsDead ?? false;
            }
            cur = cur.GetParent();
        }
        return false;
    }

    private static void ApplyAnimationWhenReady(Node2D sprite, string animName, bool loop)
    {
        if (!GodotObject.IsInstanceValid(sprite) || sprite.GetClass() != MegaSprite.spineClassName)
        {
            return;
        }

        MegaSprite mega = new(sprite);
        if (mega.IsAnimationStateReady())
        {
            mega.GetAnimationState().SetAnimation(animName, loop);
        }
        else if (sprite.IsInsideTree())
        {
            sprite.RunWhenSpineReady(mega, animState => animState.SetAnimation(animName, loop));
        }
    }

    private static void AttachStartSkipHook(Node2D sprite)
    {
        if (sprite.GetClass() != MegaSprite.spineClassName)
        {
            return;
        }

        MegaSprite mega = new(sprite);
        mega.ConnectAnimationStarted(Callable.From<GodotObject, GodotObject, GodotObject>((_, _, trackEntryObj) =>
        {
            if (trackEntryObj == null)
            {
                return;
            }
            using MegaTrackEntry entry = new(Variant.From(trackEntryObj));
            if (entry.GetAnimationName() == "Start")
            {
                AstesiaSkin spriteSkin = SpineEntriesBySprite.TryGetValue(sprite, out ActiveSpineEntry? spineEntry)
                    ? spineEntry.CurrentSkin
                    : AstesiaModConfig.SelectedSkin;
                float skipTime = spriteSkin == AstesiaSkin.DianTang ? 0.57f : 0.48f;
                if (entry.GetTrackTime() < skipTime)
                {
                    entry.SetTrackTime(skipTime);
                }
            }
        }));
    }

    private static bool HasChildSpineSprite(Node parent)
    {
        foreach (Node child in parent.GetChildren())
        {
            if (child.GetClass() == MegaSprite.spineClassName)
            {
                return true;
            }
        }
        return false;
    }

    private static ActiveSpineEntry RegisterSpine(
        Node2D sprite,
        SpineUsage usage,
        ulong? ownerNetId,
        bool isLocalPlayer,
        AstesiaSkin currentSkin)
    {
        for (int i = ActiveSpines.Count - 1; i >= 0; i--)
        {
            if (!ActiveSpines[i].SpriteRef.TryGetTarget(out Node2D? existing)
                || !GodotObject.IsInstanceValid(existing))
            {
                ActiveSpines.RemoveAt(i);
                continue;
            }
            if (ReferenceEquals(existing, sprite))
            {
                ActiveSpineEntry existingEntry = ActiveSpines[i];
                existingEntry.Usage = usage;
                existingEntry.OwnerNetId = ownerNetId;
                existingEntry.IsLocalPlayer = isLocalPlayer;
                existingEntry.CurrentSkin = currentSkin;
                SpineEntriesBySprite.AddOrUpdate(sprite, existingEntry);
                return existingEntry;
            }
        }

        ActiveSpineEntry entry = new(
            new WeakReference<Node2D>(sprite),
            usage,
            ownerNetId,
            isLocalPlayer,
            currentSkin);
        ActiveSpines.Add(entry);
        SpineEntriesBySprite.AddOrUpdate(sprite, entry);
        return entry;
    }

    private static void RegisterSelectBg(TextureRect rect)
    {
        for (int i = ActiveSelectBgs.Count - 1; i >= 0; i--)
        {
            if (!ActiveSelectBgs[i].TryGetTarget(out TextureRect? existing)
                || !GodotObject.IsInstanceValid(existing))
            {
                ActiveSelectBgs.RemoveAt(i);
                continue;
            }
            if (ReferenceEquals(existing, rect))
            {
                return;
            }
        }
        ActiveSelectBgs.Add(new WeakReference<TextureRect>(rect));
    }

    private static Texture2D? GetSelectBgTexture(AstesiaSkin skin)
    {
        if (SelectBgTextureCache.TryGetValue(skin, out Texture2D? cached) && GodotObject.IsInstanceValid(cached))
        {
            return cached;
        }

        string suffix = skin switch
        {
            AstesiaSkin.XunYao => "xunyao",
            AstesiaSkin.DianTang => "diantang",
            AstesiaSkin.QiGong => "qigong",
            _ => "default"
        };
        string path = $"{MainFile.ResPath}/images/charui/astesia_select_bg_{suffix}.png";
        Texture2D? loaded = ResourceLoader.Load<Texture2D>(path);
        if (loaded != null)
        {
            SelectBgTextureCache[skin] = loaded;
        }
        return loaded;
    }
}
