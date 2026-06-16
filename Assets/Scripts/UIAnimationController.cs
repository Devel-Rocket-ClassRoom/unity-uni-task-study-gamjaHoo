using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;

public class UIAnimationController : MonoBehaviour
{
    public Button playButton;
    public Button resetButton;
    public Button cancelButton;
    public Image boxImage;
    public TMP_Text statusText;

    private RectTransform rectTransform;
    private CanvasGroup boxCanvasGroup;
    private Vector2 initialPosition;
    private Vector3 initialScale;
    private CancellationTokenSource cts;

    private void Start()
    {
        rectTransform = boxImage.GetComponent<RectTransform>();
        boxCanvasGroup = boxImage.GetComponent<CanvasGroup>();
        initialPosition = rectTransform.anchoredPosition;
        initialScale = rectTransform.localScale;

        ResetBox();

        playButton.onClick.AddListener(PlayAnimation);
        resetButton.onClick.AddListener(ResetAnimation);
        cancelButton.onClick.AddListener(CancelAnimation);
    }

    private void PlayAnimation()
    {
        if (cts != null) return;

        cts = new CancellationTokenSource();
        RunSequenceAsync(cts.Token).Forget();
    }

    private void CancelAnimation()
    {
        cts?.Cancel();
        cts?.Dispose();
        cts = null;
        UpdateStatus("취소됨");
    }

    private void ResetAnimation()
    {
        cts?.Cancel();
        cts?.Dispose();
        cts = null;
        ResetBox();
        UpdateStatus("대기 중");
    }

    private void ResetBox()
    {
        boxCanvasGroup.alpha = 0f;
        rectTransform.anchoredPosition = initialPosition;
        rectTransform.localScale = initialScale;
        rectTransform.localEulerAngles = Vector3.zero;
    }

    private async UniTask RunSequenceAsync(CancellationToken token)
    {
        try
        {
            UpdateStatus("페이드 인");
            await FadeInAsync(1f, token);

            UpdateStatus("오른쪽 이동");
            await MoveRightAsync(1000f, 1f, token);

            UpdateStatus("확대");
            await ScaleUpAsync(1.5f, 1f, token);

            UpdateStatus("회전");
            await RotateAsync(360f, 1f, token);

            UpdateStatus("완료");
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            cts?.Dispose();
            cts = null;
        }
    }

    private async UniTask FadeInAsync(float duration, CancellationToken token)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            boxCanvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / duration);
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
        boxCanvasGroup.alpha = 1f;
    }

    private async UniTask MoveRightAsync(float distance, float duration, CancellationToken token)
    {
        Vector2 from = rectTransform.anchoredPosition;
        Vector2 to = from + new Vector2(distance, 0f);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            rectTransform.anchoredPosition = Vector2.Lerp(from, to, elapsed / duration);
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
        rectTransform.anchoredPosition = to;
    }

    private async UniTask ScaleUpAsync(float targetScale, float duration, CancellationToken token)
    {
        Vector3 from = rectTransform.localScale;
        Vector3 to = initialScale * targetScale;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            rectTransform.localScale = Vector3.Lerp(from, to, elapsed / duration);
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
        rectTransform.localScale = to;
    }

    private async UniTask RotateAsync(float degrees, float duration, CancellationToken token)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float angle = Mathf.Lerp(0f, degrees, elapsed / duration);
            rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
        rectTransform.localEulerAngles = new Vector3(0f, 0f, degrees);
    }

    private void UpdateStatus(string status)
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
