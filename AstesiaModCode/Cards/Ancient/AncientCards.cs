using BaseLib.Abstracts;
using AstesiaMod.AstesiaModCode.Config;
using AstesiaMod.AstesiaModCode.Powers;
using AstesiaMod.AstesiaModCode.Visuals;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace AstesiaMod.AstesiaModCode.Cards.Ancient;

/// <summary>
/// Astesia's exclusive Ancient card granted (upgraded) by Darv's Dusty Tome ("尘封魔典").
/// Uses CardRarity.Ancient for both vanilla DustyTome pool discovery and Ancient full-art framing,
/// and explicitly implements BaseLib's ITomeCard so DustyTomePatch resolves Astesia directly.
/// </summary>
public class PrimordialStarCodex : AstesiaModCard, ITomeCard
{
    public CharacterModel TomeCharacter => ModelDb.Character<Character.Astesia>();

    protected override int CanonicalEnergyCost => AstesiaBalanceMode.Pick(3, 2);

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        [HoverTipFactory.FromPower<StarOrbitPower>()];

    public PrimordialStarCodex() : base(3, CardType.Power, CardRarity.Ancient, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.TriggerAnim(Owner.Creature, "PowerUp", Owner.Character.PowerUpAnimDelay);

        await PowerCmd.Apply<PrimordialStarCodexPower>(
            choiceContext, Owner.Creature, 1m, Owner.Creature, this);

        AstesiaStarOrbitVfx.NotifyOrbitChanged(Owner.Creature);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
