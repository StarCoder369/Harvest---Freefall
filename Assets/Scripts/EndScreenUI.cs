using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EndScreenUI : MonoBehaviour
{
    public GameObject winPanel;
    public GameObject losePanel;
    public GameObject pausePanel;
    public TMP_Text winStats;
    public TMP_Text loseStats;
    public Button[] restartButtons;
    public Button resumeButton;
    public Button[] quitButtons;
    public Button[] mainMenuButtons;

    void Awake()
    {
        winPanel.SetActive(false);
        losePanel.SetActive(false);
        pausePanel.SetActive(false);

        foreach (Button b in restartButtons)
        {
            b.onClick.AddListener(() => GameManager.Instance.Restart());
        }

        foreach (Button b in quitButtons)
        {
            b.onClick.AddListener(() => GameManager.Instance.Quit());
        }

        foreach (Button b in mainMenuButtons)
        {
            b.onClick.AddListener(() => GameManager.Instance.MainMenu());
        }

        resumeButton.onClick.AddListener(() => GameManager.Instance.Resume());
    }

    static string Fmt(float s)
    {
        return Mathf.FloorToInt(s / 60f).ToString("00") + ":" + (s % 60f).ToString("00.0");
    }

    public void ShowPause(bool on)
    {
        pausePanel.SetActive(on);
    }

    public void ShowWin(float time, int kills, int score, int best, bool newBest)
    {
        winPanel.SetActive(true);
        winStats.text = "Time (no shop): " + Fmt(time) + "\nEnemies killed: " + kills + "\n\nSCORE: " + score +
            "\nBest: " + best + (newBest ? "   NEW BEST!" : "");
    }

    public void ShowLose(float time, int kills, int section, int total)
    {
        losePanel.SetActive(true);
        loseStats.text = "Reached section " + section + " / " + total + "\nTime: " + Fmt(time) + "\nEnemies killed: " + kills;
    }
}
