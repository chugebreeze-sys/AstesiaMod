using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using AstesiaMod.AstesiaModCode.Extensions;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace AstesiaMod.AstesiaModCode.Cards;

/// <summary>
/// Base class for Astesia's generated 0-cost Starlight Token cards.
/// Uses TokenCardPool so tokens never pollute card rewards, shops, or transforms.
/// </summary>
[Pool(typeof(TokenCardPool))]
public abstract class AstesiaTokenCard(int cost, CardType type, TargetType target)
    : CustomCardModel(cost, type, CardRarity.Token, target, showInCardLibrary: true)
{
    public override string CustomPortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    public override string BetaPortraitPath => $"beta/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
}
