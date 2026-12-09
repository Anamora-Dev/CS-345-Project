using System.Globalization;
using TMPro;
using UnityEngine;

public class BankScreenController : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset fontAsset;

    private TextMeshProUGUI summaryText;
    private int displayedDay = -1;
    private int displayedStars = -1;
    private float displayedEarnings = float.NaN;
    private float displayedTips = float.NaN;

    void OnEnable()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("BankScreen requires an active GameManager.", this);
            return;
        }

        CreateSummaryText();
        RefreshSummary(GameManager.Instance);
    }

    void Update()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager != null &&
            (gameManager.CurrentDay != displayedDay ||
             gameManager.AllTimeEarnings != displayedEarnings ||
             gameManager.AllTimeTips != displayedTips ||
             gameManager.AllTimeRatingStars != displayedStars))
        {
            RefreshSummary(gameManager);
        }
    }

    void CreateSummaryText()
    {
        if (summaryText != null)
            return;

        GameObject summaryObject = new GameObject("BankSummary", typeof(RectTransform), typeof(TextMeshProUGUI));
        summaryObject.layer = gameObject.layer;
        summaryObject.transform.SetParent(transform, false);

        RectTransform rectTransform = summaryObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.13f, 0.22f);
        rectTransform.anchorMax = new Vector2(0.87f, 0.82f);
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        summaryText = summaryObject.GetComponent<TextMeshProUGUI>();
        summaryText.font = fontAsset;
        summaryText.fontSize = 8f;
        summaryText.color = new Color32(70, 49, 39, 255);
        summaryText.alignment = TextAlignmentOptions.Left;
        summaryText.verticalAlignment = VerticalAlignmentOptions.Middle;
        summaryText.raycastTarget = false;
    }

    void RefreshSummary(GameManager gameManager)
    {
        CreateSummaryText();
        float totalMoney = gameManager.AllTimeEarnings + gameManager.AllTimeTips;
        summaryText.text = string.Format(
            CultureInfo.InvariantCulture,
            "<b>DAY {0}</b>\n\nEARNINGS: ${1:0.00}\nTIPS: ${2:0.00}\nTOTAL MONEY: ${3:0.00}\n\nTOTAL STARS: {4}",
            gameManager.CurrentDay,
            gameManager.AllTimeEarnings,
            gameManager.AllTimeTips,
            totalMoney,
            gameManager.AllTimeRatingStars);

        displayedDay = gameManager.CurrentDay;
        displayedEarnings = gameManager.AllTimeEarnings;
        displayedTips = gameManager.AllTimeTips;
        displayedStars = gameManager.AllTimeRatingStars;
    }
}
