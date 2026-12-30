using UnityEngine;

public class GroupTransparency : MonoBehaviour
{
    [Header("Transparency Control")]
    [Range(0f, 1f)]
    [Tooltip("0 = fully transparent, 1 = fully opaque")]
    public float alpha = 1f;

    [Tooltip("Apply changes automatically when alpha is modified in Inspector (editor only)")]
    public bool updateInEditor = true;

    // Cache renderers to avoid expensive GetComponentsInChildren calls every frame
    private MeshRenderer[] meshRenderers;
    private SpriteRenderer[] spriteRenderers;

    private float lastAlpha = -1f; // used to detect changes

    void Awake()
    {
        CollectRenderers();
    }

    void Start()
    {
        ApplyAlpha(); // force initial apply
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (updateInEditor)
        {
            CollectRenderers();
            ApplyAlpha();
        }
    }
#endif

    void Update()
    {
        // Only apply when alpha actually changed (cheap check)
        if (!Mathf.Approximately(alpha, lastAlpha))
        {
            ApplyAlpha();
            lastAlpha = alpha;
        }
    }

    private void CollectRenderers()
    {
        meshRenderers = GetComponentsInChildren<MeshRenderer>(true);   // include inactive
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
    }

    private void ApplyAlpha()
    {
        // 3D meshes
        foreach (var mr in meshRenderers)
        {
            if (mr == null) continue;

            Material mat = mr.material; // .material creates instance if shared
            if (mat != null && mat.HasProperty("_Color"))
            {
                Color c = mat.color;
                c.a = alpha;
                mat.color = c;
            }
        }

        // 2D sprites
        foreach (var sr in spriteRenderers)
        {
            if (sr == null) continue;

            Color c = sr.color;
            c.a = alpha;
            sr.color = c;
        }
    }

    // Public method so other scripts can control this component
    public void SetAlpha(float newAlpha)
    {
        alpha = Mathf.Clamp01(newAlpha);
        ApplyAlpha();
        lastAlpha = alpha;
    }

    // Optional: one-line fade (call from other scripts)
    public void FadeTo(float targetAlpha, float duration = 1f)
    {
        StopAllCoroutines();
        StartCoroutine(FadeCoroutine(targetAlpha, duration));
    }

    private System.Collections.IEnumerator FadeCoroutine(float target, float duration)
    {
        float start = alpha;
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            alpha = Mathf.Lerp(start, target, time / duration);
            ApplyAlpha();
            lastAlpha = alpha;
            yield return null;
        }

        alpha = target;
        ApplyAlpha();
    }
}