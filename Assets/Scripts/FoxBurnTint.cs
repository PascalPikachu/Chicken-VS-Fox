using System.Collections.Generic;
using UnityEngine;

// Multiplicative RGB tint on artwork only, after idle artwork synchronization.
[DefaultExecutionOrder(1050)]
public sealed class FoxBurnTint : MonoBehaviour
{
    private MobileBounceGame owner;
    private float elapsed;
    private sealed class State { public SpriteRenderer sprite; public Color original, applied; public bool tinted; }
    private readonly List<State> states = new List<State>();

    public void Initialize(MobileBounceGame game)
    {
        Clear();
        states.Clear();
        owner = game;
        elapsed = 0f;
        enabled = true;
        Transform artwork = transform.Find("Creature Floating Artwork");
        foreach (SpriteRenderer sprite in (artwork != null ? artwork : transform).GetComponentsInChildren<SpriteRenderer>(true))
        {
            bool excluded = false;
            for (Transform t = sprite.transform; t != null && t != transform; t = t.parent)
                if (t.name.Contains("Health Bar") || t.name.Contains("Burning Flame") || t.name.Contains("Hit Effect")) excluded = true;
            if (!excluded) states.Add(new State { sprite = sprite });
        }
    }

    private void LateUpdate()
    {
        if (owner == null) return;
        elapsed += Time.deltaTime;
        Color filter = Color.Lerp(Color.white, owner.GetFoxBurnRainbowColor(elapsed), Mathf.Clamp01(owner.foxBurnTintStrength));
        foreach (State state in states)
        {
            if (state.sprite == null || !state.sprite.enabled || state.sprite.forceRenderingOff) continue;
            Color current = state.sprite.color;
            if (!state.tinted || current != state.applied) state.original = current;
            state.applied = new Color(state.original.r * filter.r, state.original.g * filter.g,
                state.original.b * filter.b, state.original.a);
            state.sprite.color = state.applied;
            state.tinted = true;
        }
    }

    public void Clear()
    {
        enabled = false;
        foreach (State state in states)
            if (state.sprite != null && state.tinted)
            {
                if (state.sprite.color == state.applied) state.sprite.color = state.original;
                state.tinted = false;
            }
    }

    private void OnDisable() { Clear(); }
}
