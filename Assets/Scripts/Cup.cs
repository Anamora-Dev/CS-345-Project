using UnityEngine;

public class Cup : Dish
{
    // Set by Init() when spawned, or in the Inspector for cups placed in the scene.
    [SerializeField] CupDesign design;

    public CupDesign Design => design;
    protected override bool SwapsBaseSpriteOnReplace => true;

    public void Init(CupDesign newDesign)
    {
        design = newDesign;
        SetBaseSprite(newDesign.sprite);
    }
}
