using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using AstesiaMod.AstesiaModCode.Character;
using AstesiaMod.AstesiaModCode.Extensions;

namespace AstesiaMod.AstesiaModCode.Potions;

[Pool(typeof(AstesiaModPotionPool))]
public abstract class AstesiaModPotion : CustomPotionModel
{
	public override string? CustomPackedImagePath =>
		$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionImagePath();
	public override string? CustomPackedOutlinePath =>
		$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionOutlineImagePath();
}