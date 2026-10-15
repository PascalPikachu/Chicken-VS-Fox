using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button), typeof(UIButtonJuice))]
public sealed class GameEndReturnButton : MonoBehaviour
{
    [Tooltip("点击后至少等待这么久再返回，让回弹动画播放完毕；使用真实时间，不受结算暂停影响。")]
    [Min(0f)] public float returnDelay = 0.2f;
    private Button button;
    private bool returning;

    private void Awake()
    {
        button = GetComponent<Button>();
        Image image = GetComponent<Image>();
        if (image != null)
        {
            image.raycastTarget = true;
            if (button.targetGraphic == null) button.targetGraphic = image;
        }
        button.onClick.AddListener(ReturnAfterRebound);
    }

    private void ReturnAfterRebound()
    {
        if (returning) return;
        MobileBounceGame game = GetComponentInParent<MobileBounceGame>();
        if (game == null) game = FindFirstObjectByType<MobileBounceGame>();
        if (game == null) return;
        returning = true;
        game.PlaySound(MobileBounceAudio.SoundEffect.Click);
        StartCoroutine(WaitAndReturn(game));
    }

    private IEnumerator WaitAndReturn(MobileBounceGame game)
    {
        UIButtonJuice juice = GetComponent<UIButtonJuice>();
        float delay = Mathf.Max(returnDelay, juice != null && juice.juiceEnabled ? juice.releaseDuration : 0f);
        yield return new WaitForSecondsRealtime(delay);
        if (game != null) game.ReturnToMainMenu();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        returning = false;
    }
}
