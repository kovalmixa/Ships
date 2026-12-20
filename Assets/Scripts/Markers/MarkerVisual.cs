using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public enum MarkerVisibilityMode
{
    RuntimeAndEditor,
    EditorOnly
}

[DisallowMultipleComponent]
public class MarkerVisual : MonoBehaviour
{
    [SerializeField] private MarkerVisibilityMode _visibilityMode = MarkerVisibilityMode.EditorOnly;
    [SerializeField] private SpriteRenderer _runtimeSpriteRenderer;
    [SerializeField] private Sprite _editorSprite;
    [SerializeField] private Color _editorColor = Color.cyan;
    [SerializeField] private bool _drawColliderRadius = true;

    private void Reset()
    {
        _runtimeSpriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Awake()
    {
        ApplyRuntimeVisibility();
    }

    private void OnValidate()
    {
        ApplyRuntimeVisibility();
    }

    private void ApplyRuntimeVisibility()
    {
        if (_runtimeSpriteRenderer == null) return;

        bool showInRuntime = _visibilityMode == MarkerVisibilityMode.RuntimeAndEditor;
        if (_runtimeSpriteRenderer.enabled != showInRuntime) _runtimeSpriteRenderer.enabled = showInRuntime;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (_visibilityMode != MarkerVisibilityMode.EditorOnly) return;
        DrawEditorMarker();
    }

    private void OnDrawGizmosSelected()
    {
        if (_visibilityMode == MarkerVisibilityMode.RuntimeAndEditor && _drawColliderRadius)
            DrawColliderGizmo();
    }

    private void DrawEditorMarker()
    {
        if (_drawColliderRadius)
            DrawColliderGizmo();

        Sprite spriteToDraw = _editorSprite != null
            ? _editorSprite
            : (_runtimeSpriteRenderer != null ? _runtimeSpriteRenderer.sprite : null);

        if (spriteToDraw != null) Gizmos.DrawIcon(transform.position, spriteToDraw.name, allowScaling: true);
        else
        {
            Gizmos.color = _editorColor;
            Gizmos.DrawWireSphere(transform.position, 0.35f);
        }
    }

    private void DrawColliderGizmo()
    {
        if (!TryGetComponent(out CircleCollider2D circle)) return;

        Vector3 center = transform.TransformPoint(circle.offset);
        float scale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));
        Handles.color = _editorColor;
        Handles.DrawWireDisc(center, Vector3.forward, circle.radius * scale);
    }
#endif
}