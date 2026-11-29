using BaseLib.Abstracts;
using AstesiaMod.AstesiaModCode.Cards.Basic;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Extensions;
using AstesiaMod.AstesiaModCode.Relics;
using AstesiaMod.AstesiaModCode.Visuals;
using BaseLib.Utils.NodeFactories;
using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace AstesiaMod.AstesiaModCode.Character;

public class Astesia : PlaceholderCharacterModel
{
    public const string CharacterId = "Astesia";

    public static readonly Color Color = new("6B9BFF");

    public override string PlaceholderID => "regent";

    public override Color NameColor => Color;
    public override Color EnergyLabelOutlineColor => new("182B6B");
    public override Color MapDrawingColor => new("5B8BF0");

    public override CharacterGender Gender => CharacterGender.Feminine;

    public override int StartingHp => AstesiaBalanceMode.Pick(72, 80);
    public override int StartingGold => 99;

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<AstesiaStrike>(),
        ModelDb.Card<AstesiaStrike>(),
        ModelDb.Card<AstesiaStrike>(),
        ModelDb.Card<AstesiaStrike>(),
        ModelDb.Card<AstesiaDefend>(),
        ModelDb.Card<AstesiaDefend>(),
        ModelDb.Card<AstesiaDefend>(),
        ModelDb.Card<AstesiaDefend>(),
        ModelDb.Card<StarlightSlash>(),
        ModelDb.Card<OrbitCalibration>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<UbicaAstrolabeRelic>()
    ];

    public override CardPoolModel CardPool => ModelDb.CardPool<AstesiaModCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<AstesiaModRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<AstesiaModPotionPool>();

    public override Control CustomIcon
    {
        get
        {
            Control icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }

    public override NCreatureVisuals CreateCustomVisuals()
    {
        return AstesiaSkinVisuals.CreateCombatVisuals();
    }

    public override CreatureAnimator SetupCustomAnimationStates(MegaSprite controller)
    {
        CreatureAnimator animator = SetupAnimationState(
            controller,
            idleName: "Idle",
            deadName: "Die",
            deadLoop: false,
            hitName: null,
            attackName: "Attack",
            castName: "Start",
            relaxedName: "Idle");

        AnimState idle = new("Idle", isLooping: true);
        AnimState powerUp = new("Start", isLooping: false)
        {
            NextState = idle
        };
        animator.AddAnyState(CreatureAnimator.powerUpTrigger, powerUp);
        return animator;
    }

    public override float DeathAnimTime => 1.0f;

    public override string CustomEnergyCounterPath => $"{MainFile.ResPath}/scenes/astesia_energy_counter.tscn";
    public override string CustomRestSiteAnimPath => $"{MainFile.ResPath}/scenes/astesia_rest_site.tscn";
    public override string CustomMerchantAnimPath => $"{MainFile.ResPath}/scenes/astesia_merchant.tscn";
    public override string CustomCharacterSelectBg => $"{MainFile.ResPath}/scenes/astesia_bg.tscn";
    public override string CustomIconTexturePath => "character_icon_astesia.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => "char_select_astesia.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_astesia_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker_astesia.png".CharacterUiPath();
}
