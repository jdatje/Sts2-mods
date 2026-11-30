using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Count.CountCode.Character;
using Count.CountCode.Extensions;

namespace Count.CountCode.Potions;

[Pool(typeof(CountPotionPool))]
public abstract class CountPotion : CustomPotionModel
{
	public override string? CustomPackedImagePath =>
		$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionImagePath();
	public override string? CustomPackedOutlinePath =>
		$"outline/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionOutlineImagePath();
}