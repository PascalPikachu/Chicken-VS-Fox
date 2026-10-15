using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NestJuice : MonoBehaviour
{
    private MobileBounceGame owner;
    private Transform art;
    private Coroutine shake;
    private float elapsed;

    public void Initialize(MobileBounceGame game)
    {
        owner = game;
        art = new GameObject("Nest Visual Juice").transform;
        art.SetParent(transform, false);
        foreach (SpriteRenderer source in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!source.enabled || source.sprite == null) continue;
            SpriteRenderer copy = CopyRenderer(source, art);
            source.forceRenderingOff = true;
        }
    }

    private SpriteRenderer CopyRenderer(SpriteRenderer source, Transform parent)
    {
        var copy = new GameObject(source.name + " Artwork").AddComponent<SpriteRenderer>();
        copy.transform.SetParent(parent, false);
        copy.transform.position = source.transform.position;
        copy.transform.rotation = source.transform.rotation;
        Vector3 s = parent.lossyScale;
        Vector3 world = source.transform.lossyScale;
        copy.transform.localScale = new Vector3(world.x / s.x, world.y / s.y, 1f);
        copy.sprite = source.sprite;
        copy.color = source.color;
        copy.sharedMaterial = source.sharedMaterial;
        copy.sortingLayerID = source.sortingLayerID;
        copy.sortingOrder = source.sortingOrder;
        copy.flipX = source.flipX; copy.flipY = source.flipY;
        copy.drawMode = source.drawMode; copy.size = source.size;
        copy.tileMode = source.tileMode;
        return copy;
    }

    public void Hit(float healthRatio)
    {
        if (shake != null) StopCoroutine(shake);
        art.localPosition = Vector3.zero;
        shake = StartCoroutine(Shake(healthRatio));
    }

    private IEnumerator Shake(float ratio)
    {
        float amplitude = Mathf.Lerp(owner.nestShakeMaxAmplitude, owner.nestShakeMinAmplitude, Mathf.Clamp01(ratio));
        elapsed = 0f;
        while (elapsed < owner.nestShakeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, owner.nestShakeDuration));
            Vector3 displacement = new Vector3(Mathf.Sin(elapsed * owner.nestShakeFrequency * Mathf.PI * 2f),
                Mathf.Sin(elapsed * owner.nestShakeFrequency * Mathf.PI * 2.6f) * 0.35f, 0f) * amplitude * (1f-t);
            Vector3 scale = transform.lossyScale;
            art.localPosition = new Vector3(displacement.x / Mathf.Max(Mathf.Abs(scale.x),0.001f),
                displacement.y / Mathf.Max(Mathf.Abs(scale.y),0.001f), 0f);
            yield return null;
        }
        art.localPosition = Vector3.zero;
        shake = null;
    }

    public IEnumerator BreakApart()
    {
        if (shake != null) StopCoroutine(shake);
        art.localPosition = Vector3.zero;
        Shader shader = owner.nestFractureShader != null ? owner.nestFractureShader : Shader.Find("Breakout/NestFracture");
        if (shader == null) { Debug.LogError("Missing NestFracture shader."); yield break; }
        SpriteRenderer[] sources = art.GetComponentsInChildren<SpriteRenderer>();
        Vector2 min = new Vector2(float.PositiveInfinity,float.PositiveInfinity);
        Vector2 max = new Vector2(float.NegativeInfinity,float.NegativeInfinity);
        foreach (SpriteRenderer source in sources)
        {
            Bounds b = source.bounds;
            for(int x=0;x<2;x++) for(int y=0;y<2;y++)
            {
                Vector3 p=transform.InverseTransformPoint(new Vector3(x==0?b.min.x:b.max.x,y==0?b.min.y:b.max.y,b.center.z));
                min=Vector2.Min(min,p); max=Vector2.Max(max,p);
            }
        }
        if (sources.Length == 0) yield break;
        var halves = new List<Transform>();
        var materials = new List<Material>();
        var images = new List<SpriteRenderer>();
        var colors = new List<Color>();
        Matrix4x4 worldToNest = transform.worldToLocalMatrix;
        for(int side=0;side<2;side++)
        {
            Transform half=new GameObject(side==0?"Nest Left Half":"Nest Right Half").transform;
            half.SetParent(transform,false); halves.Add(half);
            foreach(SpriteRenderer source in sources)
            {
                SpriteRenderer copy=CopyRenderer(source,half);
                var material=new Material(shader);
                material.SetMatrix("_WorldToNest",worldToNest);
                material.SetVector("_NestBounds",new Vector4(min.x,min.y,max.x-min.x,max.y-min.y));
                material.SetFloat("_Side",side==0?-1f:1f);
                material.SetFloat("_CrackWidth",owner.nestCrackWidth);
                material.SetFloat("_CrackSegments",Mathf.Max(1,owner.nestCrackSegments));
                copy.sharedMaterial=material; materials.Add(material); images.Add(copy); colors.Add(copy.color);
            }
        }
        art.gameObject.SetActive(false);
        try
        {
            float time=0f;
            while(time<owner.nestBreakDuration)
            {
                time+=Time.unscaledDeltaTime;
                float t=Mathf.Clamp01(time/Mathf.Max(0.001f,owner.nestBreakDuration));
                for(int side=0;side<2;side++)
                {
                    Vector3 offset=Vector3.right*(side==0?-1f:1f)*owner.nestBreakDistance*t;
                    halves[side].position=transform.position+offset;
                    for(int j=0;j<sources.Length;j++) materials[side*sources.Length+j].SetVector("_FragmentOffset",offset);
                }
                for(int j=0;j<images.Count;j++) { Color c=colors[j]; c.a*=1f-t; images[j].color=c; }
                yield return null;
            }
        }
        finally
        {
            foreach(Material material in materials) Destroy(material);
            foreach(Transform half in halves) if(half!=null) Destroy(half.gameObject);
        }
    }
}
