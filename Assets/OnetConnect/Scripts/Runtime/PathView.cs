using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Onet.Runtime
{
    /// <summary>
    /// Draws the glowing connection line with stars placed along it
    /// (see reference screenshots). Uses a LineRenderer + pooled star sprites.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class PathView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer starPrefab;
        [SerializeField] float starSpacing = 0.9f;   // in cell units
        [SerializeField] float lineWidth = 0.12f;    // in cell units
        [SerializeField] int sortingOrder = 50;

        LineRenderer _line;
        readonly List<SpriteRenderer> _stars = new List<SpriteRenderer>();
        Coroutine _routine;

        //--------- Unity Methods ------
        void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.positionCount = 0;
            _line.sortingOrder = sortingOrder;
            _line.numCornerVertices = 4;
        }

        //--------- Unity Methods ------
        public void Show(IList<Vector3> points, float cellSize, Color color, Sprite starSprite, float duration)
        {
            if (_routine != null)
            {
                StopCoroutine(_routine);
            }

            _routine = StartCoroutine(ShowRoutine(points, cellSize, color, starSprite, duration));
        }

        IEnumerator ShowRoutine(IList<Vector3> points, float cellSize, Color color, Sprite starSprite, float duration)
        {
            _line.positionCount = points.Count;
            for (int pointIndex = 0; pointIndex < points.Count; pointIndex++)
            {
                _line.SetPosition(pointIndex, points[pointIndex]);
            }

            _line.startWidth = _line.endWidth = lineWidth * cellSize;
            _line.startColor = _line.endColor = color;

            // Stars at corners and evenly spaced along each segment
            int used = 0;
            float spacing = starSpacing * cellSize;
            for (int index = 0; index < points.Count - 1; index++)
            {
                Vector3 firstPoint = points[index], secondPoint = points[index + 1];
                float len = Vector3.Distance(firstPoint, secondPoint);
                int count = Mathf.Max(1, Mathf.FloorToInt(len / spacing));
                for (int starIndex = (index == 0 ? 1 : 0); starIndex < count; starIndex++)
                {
                    PlaceStar(ref used, Vector3.Lerp(firstPoint, secondPoint, (float)starIndex / count), cellSize, starSprite);
                }
            }
            for (int starIndex = used; starIndex < _stars.Count; starIndex++)
            {
                _stars[starIndex].gameObject.SetActive(false);
            }

            // Fade out
            for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
            {
                float alpha = elapsed < duration * 0.6f ? 1f : 1f - (elapsed - duration * 0.6f) / (duration * 0.4f);
                var fadedColor = color;
                fadedColor.a = alpha;
                _line.startColor = _line.endColor = fadedColor;
                for (int index = 0; index < used; index++)
                {
                    _stars[index].color = new Color(1, 1, 1, alpha);
                }

                yield return null;
            }
            Hide();
        }

        void PlaceStar(ref int used, Vector3 pos, float cellSize, Sprite sprite)
        {
            if (starPrefab == null)
            {
                return;
            }

            if (used >= _stars.Count)
            {
                _stars.Add(Instantiate(starPrefab, transform));
            }

            var star = _stars[used++];
            if (sprite != null)
            {
                star.sprite = sprite;
            }

            star.sortingOrder = sortingOrder + 1;
            star.transform.position = pos;
            star.transform.localScale = Vector3.one * cellSize * 0.45f;
            star.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _line.positionCount = 0;
            foreach (var star in _stars)
            {
                star.gameObject.SetActive(false);
            }
        }
    }
}
