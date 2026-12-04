using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RecipeRow : MonoBehaviour
{
    public Image icon;
    public TMP_Text label;
    public CanvasGroup group;   // add a CanvasGroup to the prefab root

    public void Init(MenuEntry entry, bool unlocked, Action<MenuEntry> onClick)
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        if (entry == null) return;

        label.text = entry.displayName;
        icon.sprite = entry.listIcon;
        icon.color = unlocked ? Color.white : Color.black;

        var button = GetComponent<Button>();
        if (button != null)
        {
            button.interactable = unlocked;
            button.onClick.RemoveAllListeners();
            if (onClick != null)
                button.onClick.AddListener(() => onClick(entry));
        }

        if (group != null)
            group.alpha = unlocked ? 1f : 0.4f;
    }
}
