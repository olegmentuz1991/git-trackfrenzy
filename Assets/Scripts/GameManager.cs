using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class GameManager : MonoBehaviour
{
    public TMP_Text coinsText;
    private int coinsCount;

    [Header("Timer UI")]
    public TMP_Text timeText;
    public TMP_Text recordText;
    public Animator finishPanel;

    public PlayerController pc;
    public Slider gear;
    public float minGear =5;
    public float maxGear = 20;

    [Header("Audio")]
    private AudioSource source;
    public AudioClip coinSound;
    public AudioClip hitTheRoof;

    public static GameManager instance;

    // Timer
    private float runTime;
    private bool isRunning = true;
    private bool finished = false;

    private const string RecordKey = "TRACK_RECORD_TIME"; // секунды

    private void Awake()
    {
        instance = this;
    }

    void Start()
    {
        gear.minValue = minGear;
        gear.maxValue = maxGear;
        gear.value = minGear;

        source = GetComponent<AudioSource>();

        coinsText.text = coinsCount.ToString();

        // показать рекорд при старте
        float record = PlayerPrefs.GetFloat(RecordKey, -1f);
        recordText.text = (record > 0f) ? FormatTime(record) : "--:--.---";
    }

    void Update()
    {
        if (!isRunning) return;

        runTime += Time.deltaTime;
        if (timeText != null)
            timeText.text = FormatTime(runTime);
    }

    public void CollectCoins()
    {
        coinsCount++;
        if (coinsText != null) coinsText.text = coinsCount.ToString();

        if (coinSound != null)
        {
            source.PlayOneShot(coinSound);
        }
    }

    public void HitTheRoof()
    {
        if (hitTheRoof != null)
        {
            source.PlayOneShot(hitTheRoof);
        }
    }

    public void Finish()
    {
        if (finished) return; // чтобы не срабатывало 2 раза

        finishPanel.SetBool("On", true) ;

        finished = true;
        isRunning = false;

        // проверка рекорда
        float record = PlayerPrefs.GetFloat(RecordKey, -1f);

        bool isNewRecord = (record < 0f) || (runTime < record);
        if (isNewRecord)
        {
            PlayerPrefs.SetFloat(RecordKey, runTime);
            PlayerPrefs.Save();
            record = runTime;
        }

        // обновим UI
        if (timeText != null) timeText.text = FormatTime(runTime);
        if (recordText != null) recordText.text = FormatTime(record);

        // тут можно показать “New Record!” или окно финиша
        // Debug.Log(isNewRecord ? "NEW RECORD!" : "Finished");
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(0);
    }

    // Формат: mm:ss.fff
    private static string FormatTime(float t)
    {
        if (t < 0f) return "--:--.---";
        int minutes = Mathf.FloorToInt(t / 60f);
        float seconds = t - minutes * 60f;
        return $"{minutes:00}:{seconds:00.000}";
    }

    // Опционально: сброс рекорда (можно повесить на кнопку)
    public void ResetRecord()
    {
        PlayerPrefs.DeleteKey(RecordKey);
        PlayerPrefs.Save();
        if (recordText != null) recordText.text = "--:--.---";
    }

    public void ChangeGear()
    {
        if (pc != null)
        {
            pc.maxSpeed = gear.value;
        }
    }
}