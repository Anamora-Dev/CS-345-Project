
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RecipesApp : MonoBehaviour
{
    [Header("Views")]
    public GameObject listView;
    public GameObject detailView;

    [Header("List")]
    public Transform listContent;
    public ScrollRect listScroll;
    public RecipeRow rowPrefab;

    [Header("Detail")]
    public TMP_Text titleText;
    public Transform detailContent;
    public ScrollRect detailScroll;
    public RecipeGuideStepRow guideRowPrefab;

    void OnEnable()
    {
        if (RecipeBook.Instance == null)
        {
            Debug.LogError($"{name}: no RecipeBook found. Add one to the first scene that loads.", this);
            return;
        }

        RecipeBook.Instance.OnChanged += BuildList;
        ShowList();
    }

    void OnDisable()
    {
        if (RecipeBook.Instance != null)
            RecipeBook.Instance.OnChanged -= BuildList;
    }

    public void ShowList()
    {
        detailView.SetActive(false);
        listView.SetActive(true);
        BuildList();
    }

    void BuildList()
    {
        Clear(listContent);

        foreach (var entry in RecipeBook.Instance.All)
        {
            if (entry == null) continue;

            var row = Instantiate(rowPrefab, listContent);
            row.Init(entry, RecipeBook.Instance.IsUnlocked(entry), ShowDetail);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)listContent);

        if (listScroll != null)
            listScroll.verticalNormalizedPosition = 1f;
    }

    void ShowDetail(MenuEntry entry)
    {
        listView.SetActive(false);
        detailView.SetActive(true);
        titleText.text = entry.displayName;
        Clear(detailContent);

        int stepNum = 1;

        if (entry.guideLines != null)
            foreach (var line in entry.guideLines)
                AddRow(stepNum++, line.tool, line.icons);

        if (entry.showAssemblyRow && entry.recipe != null)
            AddRow(stepNum++, "Assemble", GetAssemblyStack(entry.recipe).ToArray());

        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)detailContent);

        if (detailScroll != null)
            detailScroll.verticalNormalizedPosition = 1f;
    }

    void AddRow(int stepNumber, string tool, Sprite[] sprites)
    {
        if (guideRowPrefab == null)
        {
            Debug.LogError($"{name}: guideRowPrefab is not assigned on RecipesApp", this);
            return;
        }

        var row = Instantiate(guideRowPrefab, detailContent);
        row.Setup(stepNumber, tool, sprites);
    }

    List<Sprite> GetAssemblyStack(Recipe recipe)
    {
        var stack = new List<(int step, Sprite sprite)>();
        if (recipe.steps == null) return new List<Sprite>();

        for (int i = 0; i < recipe.steps.Length; i++)
        {
            var step = recipe.steps[i];
            Sprite s = step.plateSprite;

            if (s == null && step.plateVisual != null)
            {
                var sr = step.plateVisual.GetComponentInChildren<SpriteRenderer>();
                if (sr != null) s = sr.sprite;
            }

            if (s == null) continue;

            var action = step.visualAction;

            if (step.placementType == Recipe.StepPlacementType.ReplaceWholeSprite)
                action = Recipe.VisualAction.ReplaceWholePlate;

            switch (action)
            {
                case Recipe.VisualAction.AddLayer:
                    stack.Add((i, s));
                    break;

                case Recipe.VisualAction.ReplaceWholePlate:
                    stack.Clear();
                    stack.Add((i, s));
                    break;

                case Recipe.VisualAction.ReplacePreviousLayer:
                    int idx = stack.FindIndex(e => e.step == step.targetStepIndex);
                    if (idx >= 0) stack[idx] = (i, s);
                    else stack.Add((i, s));
                    break;
            }
        }

        var result = new List<Sprite>();
        foreach (var e in stack) result.Add(e.sprite);
        return result;
    }

    void Clear(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }
}
