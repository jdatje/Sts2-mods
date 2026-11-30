using BaseLib.Abstracts;
using Count.CountCode.Extensions;
using Godot;

namespace Count.CountCode.Character;

public class CountPotionPool : CustomPotionPoolModel
{
    public override Color LabOutlineColor => TheCount.Color;
    

    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
}