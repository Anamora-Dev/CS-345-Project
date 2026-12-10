
using UnityEngine;

public class Plate : Dish
{
    protected override bool CanServeCompletedPrefix => true;

    public void Init(PlateDesign design)
    {
        SetBaseSprite(design.sprite);
    }
}
