using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BankScreenController : MonoBehaviour
{
    [SerializeField] private TMP_FontAsset fontAsset;
    [SerializeField] private RectTransform screenArea;   // drag the phone's screen rect here (optional)
    [SerializeField] private Color backgroundColor = Color.white;
    [SerializeField] private float padding = 8f;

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

        RectTransform parent = screenArea != null ? screenArea : (RectTransform)transform;

        // White background that stretches to fill the phone screen
        GameObject bgObject = new GameObject("BankSummaryBackground", typeof(RectTransform), typeof(Image));
        bgObject.layer = gameObject.layer;
        bgObject.transform.SetParent(parent, false);
        // bgObject.transform.SetSiblingIndex(0); // uncomment to send the panel behind its siblings

        RectTransform bgRect = bgObject.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        Image bgImage = bgObject.GetComponent<Image>();
        bgImage.color = backgroundColor;
        bgImage.raycastTarget = false;

        // Text fills the background with padding
        GameObject summaryObject = new GameObject("BankSummary", typeof(RectTransform), typeof(TextMeshProUGUI));
        summaryObject.layer = gameObject.layer;
        summaryObject.transform.SetParent(bgObject.transform, false);

        RectTransform rectTransform = summaryObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = new Vector2(padding, padding);
        rectTransform.offsetMax = new Vector2(-padding, -padding);

        summaryText = summaryObject.GetComponent<TextMeshProUGUI>();
        summaryText.font = fontAsset;

        // Tighter spacing
        summaryText.lineSpacing = -20f;
        summaryText.paragraphSpacing = 0f;
        summaryText.characterSpacing = -2f;
        summaryText.wordSpacing = -5f;

        // Thicker letters
        summaryText.fontStyle = FontStyles.Bold;
        summaryText.fontMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.2f);

        summaryText.enableVertexGradient = false;
        summaryText.color = new Color32(11, 61, 31, 255);   // dark green, hardcoded
        summaryText.fontMaterial.SetColor(ShaderUtilities.ID_FaceColor, Color.white);   // stops the font material from tinting it
        summaryText.alignment = TextAlignmentOptions.Left;
        summaryText.verticalAlignment = VerticalAlignmentOptions.Middle;
        summaryText.raycastTarget = false;

        // Shrink text to fit instead of overflowing
        summaryText.enableAutoSizing = true;
        summaryText.fontSizeMin = 5f;
        summaryText.fontSizeMax = 10f;
        summaryText.overflowMode = TextOverflowModes.Truncate;
    }

    void RefreshSummary(GameManager gameManager)
    {
        CreateSummaryText();
        float totalMoney = gameManager.AllTimeEarnings + gameManager.AllTimeTips;

        // Small spacer between sections
        const string gap = "<size=40%>\n</size>";

        summaryText.text = string.Format(
            CultureInfo.InvariantCulture,
            "<b>DAY {0}/60</b>\n" + gap +
            "TOTAL EARNINGS: ${1:0.00}\n" + gap +
            "TOTAL TIPS: ${2:0.00}\n" + gap +
            "TOTAL MONEY: ${3:0.00}\n" + gap +
            "STARS: {4}",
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