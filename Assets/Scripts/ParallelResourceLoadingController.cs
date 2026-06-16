using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;

public class ParallelResourceLoadingController : MonoBehaviour
{
    public Button loadButton;
    public Button cancelButton;
    public Slider resource1Slider;
    public Slider resource2Slider;
    public Slider resource3Slider;
    public Slider totalSlider;
    public TMP_Text resource1Text;
    public TMP_Text resource2Text;
    public TMP_Text resource3Text;
    public TMP_Text totalText;
    public TMP_Text statusText;

    private CancellationTokenSource userCts;
    private CancellationTokenSource timeoutCts;
    private float[] progresses = new float[3];

    private void Start()
    {
        ResetUI();
        loadButton.onClick.AddListener(StartLoading);
        cancelButton.onClick.AddListener(CancelLoading);
    }

    private void StartLoading()
    {
        if (userCts != null) return;

        ResetUI();
        userCts = new CancellationTokenSource();
        timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        RunLoadingAsync().Forget();
    }

    private void CancelLoading()
    {
        userCts?.Cancel();
    }

    private async UniTask RunLoadingAsync()
    {
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            userCts.Token, timeoutCts.Token);

        try
        {
            UpdateStatus("로딩 중...");

            await UniTask.WhenAll(
                LoadResourceAsync(0, 3f, resource1Slider, resource1Text, linkedCts.Token),
                LoadResourceAsync(1, 2f, resource2Slider, resource2Text, linkedCts.Token),
                LoadResourceAsync(2, 1f, resource3Slider, resource3Text, linkedCts.Token)
            );

            UpdateStatus("로딩 완료!");
        }
        catch (OperationCanceledException)
        {
            if (userCts.IsCancellationRequested)
                UpdateStatus("취소");
            else
                UpdateStatus("타임아웃");
        }
        finally
        {
            userCts?.Dispose();
            userCts = null;
            timeoutCts?.Dispose();
            timeoutCts = null;
        }
    }

    private async UniTask LoadResourceAsync(int index, float duration, Slider slider, TMP_Text text, CancellationToken token)
    {
        IProgress<float> progress = Progress.Create<float>(value =>
        {
            progresses[index] = value;
            slider.value = value;
            text.text = $"리소스 {index + 1}: {Mathf.RoundToInt(value * 100)}%";
            UpdateTotalProgress();
        });

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            progress.Report(Mathf.Clamp01(elapsed / duration));
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
        progress.Report(1f);
    }

    private void UpdateTotalProgress()
    {
        float total = (progresses[0] + progresses[1] + progresses[2]) / 3f;
        totalSlider.value = total;
        totalText.text = $"전체: {Mathf.RoundToInt(total * 100)}%";
    }

    private void UpdateStatus(string status)
    {
        statusText.text = status;
    }

    private void ResetUI()
    {
        progresses = new float[3];
        resource1Slider.value = 0f;
        resource2Slider.value = 0f;
        resource3Slider.value = 0f;
        totalSlider.value = 0f;
        resource1Text.text = "리소스 1: 0%";
        resource2Text.text = "리소스 2: 0%";
        resource3Text.text = "리소스 3: 0%";
        totalText.text = "전체: 0%";
        UpdateStatus("대기 중");
    }

    private void OnDestroy()
    {
        userCts?.Cancel();
        userCts?.Dispose();
        timeoutCts?.Cancel();
        timeoutCts?.Dispose();
    }
}
