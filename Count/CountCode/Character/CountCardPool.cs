using BaseLib.Abstracts;
using Count.CountCode.Extensions;
using Godot;

namespace Count.CountCode.Character;

public class CountCardPool : CustomCardPoolModel
{
    public override string Title => TheCount.CharacterId; //This is not a display name.
    
    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();


    /* Card frame colour. BaseLib feeds this colour's HSV into the game's frame shader.
       Base characters use red, green, blue, pink and orange, so we stay clear of those. */
    public override Color ShaderColor => new("4b2a5e"); // midnight violet
    
    //Alternatively, leave these values at 1 and provide a custom frame image.
    /*public override Texture2D CustomFrame(CustomCardModel card)
    {
        //This will attempt to load Count/images/cards/frame.png
        return PreloadManager.Cache.GetTexture2D("cards/frame.png".ImagePath());
    }*/

    //Color of small card icons
    public override Color DeckEntryCardColor => new("4b2a5e");
    
    public override bool IsColorless => false;
}