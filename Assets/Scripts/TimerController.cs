using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;

public class TimerController : MonoBehaviour
{
    public TMP_Text timeText;
    public TMP_Text statusText;
    public Button startButton;
    public Button stopButton;
    public Button resumeButton;
    public Button resetButton;

    public int InitialTime = 10;
    private int currentTime;
    private CancellationTokenSource cts;

    private void Start()
    {
        currentTime = InitialTime;
        UpdateTimeText();
        UpdateStatusText("대기 중");

        startButton.onClick.AddListener(StartTimer);
        stopButton.onClick.AddListener(PauseTimer);
        resumeButton.onClick.AddListener(ResumeTimer);
        resetButton.onClick.AddListener(ResetTimer);
    }

    private void StartTimer()
    {
        if (cts != null) return;

        cts = new CancellationTokenSource();
        RunTimerAsync(cts.Token).Forget();
        UpdateStatusText("진행 중");
    }

    private void PauseTimer()
    {
        cts?.Cancel();
        cts?.Dispose();
        cts = null;
        UpdateStatusText("일시정지");
    }

    private void ResumeTimer()
    {
        if (cts != null || currentTime <= 0) return;

        cts = new CancellationTokenSource();
        RunTimerAsync(cts.Token).Forget();
        UpdateStatusText("진행 중");
    }

    private void ResetTimer()
    {
        cts?.Cancel();
        cts?.Dispose();
        cts = null;
        currentTime = InitialTime;
        UpdateTimeText();
        UpdateStatusText("대기 중");
    }

    private async UniTask RunTimerAsync(CancellationToken token)
    {
        while (currentTime > 0)
        {
            try
            {
                await UniTask.Delay(1000, cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            currentTime--;
            UpdateTimeText();

            if (currentTime <= 0)
            {
                cts?.Dispose();
                cts = null;
                UpdateStatusText("종료");
            }
        }
    }

    private void UpdateTimeText()
    {
        timeText.text = $"{currentTime / 60:D2}:{currentTime % 60:D2}";
    }

    private void UpdateStatusText(string status)
    {
        statusText.text = status;
    }

    private void OnDestroy()
    {
        cts?.Cancel();
        cts?.Dispose();
        cts = null;
    }
}
