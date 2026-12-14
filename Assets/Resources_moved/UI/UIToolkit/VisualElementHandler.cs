using Cysharp.Threading.Tasks;
using System.Threading;
using UnityEngine.UIElements;

namespace Assets.Resources_moved.UI.UIToolkit
{
    public static class VisualElementHandler
    {
        public static void SetPickingModeRecursive(VisualElement element, PickingMode mode)
        {
            if (element == null) return;
            element.pickingMode = mode;
            foreach (var child in element.Children()) SetPickingModeRecursive(child, mode);
        }

        public static async UniTask WaitForLayoutAsync(VisualElement target, CancellationToken ct)
        {
            if (target == null) return;
            await UniTask.Yield(PlayerLoopTiming.Update, ct);

            if (float.IsNaN(target.layout.width) || target.layout.width <= 0f)
            {
                var tcs = new UniTaskCompletionSource();
                void OnGeometryChanged(GeometryChangedEvent evt)
                {
                    target.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
                    tcs.TrySetResult();
                }
                target.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
                using var _ = ct.Register(() =>
                {
                    target.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
                    tcs.TrySetCanceled();
                });
                await tcs.Task;
            }
        }
    }
}
