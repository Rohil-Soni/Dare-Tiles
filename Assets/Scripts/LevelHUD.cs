using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Level screen overlay: shows a "scan a tile" hint, then slides up a sheet with the focused
/// dare's text and a countdown timer sized to the level's time limit.
/// </summary>
public class LevelHUD : MonoBehaviour
{
    public DareTileSpawner spawner;

    [Header("Hint")]
    public CanvasGroup hint;

    [Header("Dare sheet")]
    public RectTransform sheet;
    public Text dareNumberText;
    public Text dareText;
    public GameObject startButton;
    public GameObject timerRow;
    public Image timerFill;
    public Text timerText;
    public Text timerCaption;

    [Tooltip("Seconds to wait before hiding the sheet after the tile leaves view")]
    public float hideDelay = 1.2f;

    DareData.Level level;
    int currentDare;
    float lostAt = -1f;
    bool sheetOpen;
    bool running;
    float remaining;
    float sheetHiddenY, sheetShownY;

    void Start()
    {
        int n = Mathf.Clamp(DareData.LevelFromName(SceneManager.GetActiveScene().name), 1, DareData.Levels.Length);
        level = DareData.Levels[n - 1];

        sheetShownY = sheet.anchoredPosition.y;
        sheetHiddenY = sheetShownY - sheet.rect.height - 200f;
        sheet.anchoredPosition = new Vector2(sheet.anchoredPosition.x, sheetHiddenY);
        ResetTimer();

        if (spawner != null) spawner.OnDareFocused += OnDareFocused;
    }

    void OnDestroy()
    {
        if (spawner != null) spawner.OnDareFocused -= OnDareFocused;
    }

    void OnDareFocused(int dare)
    {
        if (dare == 0)
        {
            lostAt = Time.time;
            return;
        }
        lostAt = -1f;
        if (running && dare != currentDare) return; // keep the dare being performed on screen

        currentDare = dare;
        dareNumberText.text = $"DARE #{dare:00}";
        dareText.text = DareData.Text(dare);
        sheetOpen = true;
    }

    void Update()
    {
        if (lostAt > 0f && !running && Time.time - lostAt > hideDelay)
        {
            sheetOpen = false;
            lostAt = -1f;
        }

        float targetY = sheetOpen ? sheetShownY : sheetHiddenY;
        Vector2 p = sheet.anchoredPosition;
        p.y = Mathf.Lerp(p.y, targetY, Time.unscaledDeltaTime * 10f);
        sheet.anchoredPosition = p;

        if (hint != null)
        {
            hint.alpha = Mathf.MoveTowards(hint.alpha, sheetOpen ? 0f : 1f, Time.unscaledDeltaTime * 4f);
            hint.blocksRaycasts = !sheetOpen;
        }

        if (!running) return;

        remaining -= Time.deltaTime;
        if (remaining <= 0f)
        {
            remaining = 0f;
            running = false;
            timerText.text = "0";
            timerCaption.text = "TIME'S UP!";
            timerFill.color = new Color32(255, 64, 64, 255);
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
        else
        {
            timerText.text = Mathf.CeilToInt(remaining).ToString();
            if (remaining <= 5f) timerFill.color = new Color32(255, 64, 64, 255);
        }
        timerFill.fillAmount = remaining / level.seconds;
    }

    public void StartTimer()
    {
        running = true;
        remaining = level.seconds;
        startButton.SetActive(false);
        timerRow.SetActive(true);
        timerCaption.text = "PERFORM!";
        timerFill.color = level.color;
    }

    /// <summary>Done / skip: stop the timer and give every tile a fresh dare.</summary>
    public void FinishDare()
    {
        ResetTimer();
        if (spawner != null) spawner.Reshuffle();
    }

    public void ResetTimer()
    {
        running = false;
        remaining = level.seconds;
        startButton.SetActive(true);
        timerRow.SetActive(false);
        timerFill.fillAmount = 1f;
    }
}
