using BaseLib.Abstracts;
using AstesiaMod.AstesiaModCode.Extensions;
using Godot;

namespace AstesiaMod.AstesiaModCode.Character;

public class AstesiaModCardPool : CustomCardPoolModel
{
    public override string Title => Astesia.CharacterId;

    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();

    // Shift card frame HSV from crimson toward Astesia's starry royal indigo-blue.
    public override float H => 0.63f;
    public override float S => 0.95f;
    public override float V => 0.95f;

    public override Color DeckEntryCardColor => Astesia.Color;

    public override Color EnergyOutlineColor => new("060C24");

    public override bool IsColorless => false;
}
