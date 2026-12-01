using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class WinConfetti : MonoBehaviour
{
    [SerializeField, Min(1)] private int ribbonCount = 100;

    private static readonly Color32[] Colors =
    {
        new Color32(255, 92, 142, 255),
        new Color32(255, 207, 64, 255),
        new Color32(70, 194, 255, 255),
        new Color32(165, 110, 255, 255),
        new Color32(88, 224, 146, 255)
    };

    private void OnEnable()
    {
        StartCoroutine(Play());
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        foreach (Transform ribbon in transform)
            Destroy(ribbon.gameObject);
    }

    private IEnumerator Play()
    {
        yield return null;

        var area = (RectTransform)transform;
        var canvas = GetComponentInParent<Canvas>();

        if (canvas == null || !(canvas.rootCanvas.transform is RectTransform canvasRect))
            yield break;

        Rect screen = canvasRect.rect;
        Vector2 screenLeft = area.InverseTransformPoint(
            canvasRect.TransformPoint(new Vector3(screen.xMin, screen.center.y, 0f)));
        Vector2 screenRight = area.InverseTransformPoint(
            canvasRect.TransformPoint(new Vector3(screen.xMax, screen.center.y, 0f)));
        float screenWidth = Mathf.Abs(screenRight.x - screenLeft.x);

        Rect panel = area.rect;

        for (int i = 0; i < ribbonCount; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Vector2 start = panel.center + new Vector2(
                side * panel.width * Random.Range(0.30f, 0.48f),
                panel.height * Random.Range(-0.20f, 0.30f));

            float edgeX = side < 0f ? screenLeft.x : screenRight.x;
            Vector2 end = new Vector2(
                edgeX + side * screenWidth * 0.08f,
                start.y + screenWidth * Random.Range(-0.12f, 0.10f));

            StartCoroutine(Fly(start, end, screenWidth));
        }
    }

    private IEnumerator Fly(Vector2 start, Vector2 end, float screenWidth)
    {
        yield return new WaitForSecondsRealtime(Random.Range(0f, 0.35f));

        var ribbon = new GameObject("Ribbon", typeof(RectTransform), typeof(Image));
        var rect = (RectTransform)ribbon.transform;
        rect.SetParent(transform, false);

        float width = screenWidth * Random.Range(0.004f, 0.008f);
        rect.sizeDelta = new Vector2(width, width * Random.Range(2f, 3.2f));

        Image image = ribbon.GetComponent<Image>();
        image.color = Colors[Random.Range(0, Colors.Length)];
        image.raycastTarget = false;

        float duration = Random.Range(0.45f, 0.85f);
        float arc = screenWidth * Random.Range(0.02f, 0.10f);
        float angle = Random.Range(0f, 360f);
        float spin = Random.Range(-540f, 540f);

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float t = elapsed / duration;
            float travel = t * (0.65f + 0.35f * t);
            Vector2 position = Vector2.LerpUnclamped(start, end, travel);
            position.y += Mathf.Sin(t * Mathf.PI) * arc;

            rect.localPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle + spin * t);

            yield return null;
        }

        rect.localPosition = end;
        Destroy(ribbon);
    }
}