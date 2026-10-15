using UnityEngine;

// Inspector navigation only. The references point to the actual library sources used by gameplay.
public class CompanionArtRow : MonoBehaviour
{
    [Tooltip("稳定的玩法标识，不随显示名称改变。")]
    public string gameplayKey;
    public bool reservedOnly;
    public Transform choiceCard;
    public Transform followingChick;
    public Transform firedEgg;
    [Tooltip("该种鸡蛋衍生的美术素材。可点击引用定位后更换 Sprite、颜色、缩放或子节点。")]
    public Transform[] effects;
}
