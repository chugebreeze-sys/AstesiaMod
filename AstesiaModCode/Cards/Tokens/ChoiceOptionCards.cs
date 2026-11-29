using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using AstesiaMod.AstesiaModCode.Extensions;
using AstesiaMod.AstesiaModCode.Powers;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace AstesiaMod.AstesiaModCode.Cards.Tokens;

/// <summary>
/// Hidden modal choice option cards used with CardSelectCmd.FromChooseACardScreen
/// for selecting a basic Constellation sign (Taurus / Cygnus / Draco).
/// Excluded from CardLibrary, card rewards, shops, and combat random generation.
/// </summary>
[Pool(typeof(TokenCardPool))]
public abstract class AstesiaChoiceOptionCard()
    : CustomCardModel(0, CardType.Skill, CardRarity.Token, TargetType.Self, showInCardLibrary: false)
{
    public override bool CanBeGeneratedInCombat => false;

    public override string CustomPortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    public override string BetaPortraitPath => $"beta/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
}

public class ChooseTaurusOption : AstesiaChoiceOptionCard
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<TaurusSignPower>()];
}

public class ChooseCygnusOption : AstesiaChoiceOptionCard
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<CygnusSignPower>()];
}

public class ChooseDracoOption : AstesiaChoiceOptionCard
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<DracoSignPower>()];
}
