using UnityEngine;

public sealed class HealthBarFollower : MonoBehaviour
{
    private Transform target;
    public Transform Target => target;
    private float worldYOffset;

    public void Initialize(Transform targetTransform, float fixedTargetWorldHeight, float bottomEdgeOffset)
    {
        target = targetTransform;
        worldYOffset = -Mathf.Abs(fixedTargetWorldHeight) * 0.5f - bottomEdgeOffset;
        LateUpdate();
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        // Follow the target's position, but never inherit its squash, stretch, or rotation.
        transform.position = target.position + Vector3.up * worldYOffset;
        EnemyHealthBarArt art = GetComponent<EnemyHealthBarArt>();
        if (art != null)
            transform.position += art.positionOffset;
        transform.rotation = Quaternion.identity;

        // Match the target's front/back depth so a large front object cannot make this
        // independent bar appear above objects that are actually closer to the player.
        int baseOrder = Mathf.Clamp(60 - Mathf.RoundToInt(target.position.y * 2f), 10, 90);
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;

            // Keep the bar in the target's depth band. A nearer object can therefore
            // cover a farther object's bar instead of the bar jumping to the front.
            Transform part = renderers[i].transform;
            while (part.parent != null && part.parent != transform)
                part = part.parent;
            int layerOffset = part.name == "Fill" ? 2 :
                (part.name == "Damage Fill" ? 1 : 0);
            renderers[i].sortingOrder = baseOrder + layerOffset;
        }
    }
}
