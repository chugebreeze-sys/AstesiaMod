using BaseLib.Abstracts;
using AstesiaMod.AstesiaModCode.Extensions;
using Godot;

namespace AstesiaMod.AstesiaModCode.Character;

public class AstesiaModPotionPool : CustomPotionPoolModel
{
    public override Color LabOutlineColor => Astesia.Color;

    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
}
