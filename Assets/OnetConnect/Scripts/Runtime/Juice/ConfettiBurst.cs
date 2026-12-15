using UnityEngine;
using UnityEngine.UI;

namespace Onet.Runtime.Juice
{
    /// <summary>
    /// UI confetti for the win card: two cannons low on the sides fire paper pieces that arc up over the stars,
    /// flutter and fall.
    /// Lives on a full-screen RectTransform above the card (so it draws over the popup's dim overlay, which world-space
    /// particles cannot), creates its pieces once and reuses them. Runs on unscaled time like the rest of the win card.
    /// </summary>
    public class ConfettiBurst : MonoBehaviour
    {
        [SerializeField] int count = 110;
        [SerializeField] float lifetime = 2.8f;
        [SerializeField]
        Color[] colors =
        {
            new Color(0.96f, 0.45f, 0.42f), new Color(1f, 0.78f, 0.26f), new Color(0.35f, 0.75f, 0.4f),
            new Color(0.35f, 0.66f, 0.95f), new Color(0.62f, 0.46f, 0.88f), new Color(1f, 0.62f, 0.78f),
        };

        //--------- Unity Methods ------
        void Awake()
        {
            _pieces = new Piece[count];
            for (int index = 0; index < count; index++)
            {
                var go = new GameObject("Confetti", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(transform, false);
                rt.sizeDelta = Random.value < 0.3f ? new Vector2(20, 20) : new Vector2(16, 30);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                _pieces[index] = new Piece { rt = rt, img = img };
                go.SetActive(false);
            }
        }

        void Update()
        {
            if (!_running)
            {
                return;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _time += dt;
            bool alive = false;
            for (int pieceIndex = 0; pieceIndex < _pieces.Length; pieceIndex++)
            {
                ref var piece = ref _pieces[pieceIndex];
                if (_time < piece.delay)
                {
                    alive = true;
                    continue;
                }
                piece.age += dt;
                if (piece.age > lifetime)
                {
                    if (piece.rt.gameObject.activeSelf)
                    {
                        piece.rt.gameObject.SetActive(false);
                    }

                    continue;
                }
                alive = true;
                if (!piece.rt.gameObject.activeSelf)
                {
                    piece.rt.gameObject.SetActive(true);
                }

                piece.vel.y -= 2600f * dt;                                  // gravity
                piece.vel *= 1f - 1.6f * dt;                                // air drag
                if (piece.vel.y < -420f)
                {
                    piece.vel.y = -420f;
                    // paper falls slowly
                }

                piece.pos += piece.vel * dt + new Vector2(Mathf.Sin(piece.age * piece.flip) * 40f * dt, 0f);
                piece.angle += piece.spin * dt;

                piece.rt.anchoredPosition = piece.pos;
                piece.rt.localRotation = Quaternion.Euler(0f, 0f, piece.angle);
                piece.rt.localScale = new Vector3(Mathf.Cos(piece.age * piece.flip), 1f, 1f);   // tumbling paper
                var pieceColor = piece.img.color;
                pieceColor.a = Mathf.Clamp01((lifetime - piece.age) / 0.6f);
                piece.img.color = pieceColor;
            }
            _running = alive;
        }

        void OnDisable()
        {
            _running = false;
            if (_pieces != null)
            {
                foreach (var piece in _pieces)
                {
                    if (piece.rt != null)
                    {
                        piece.rt.gameObject.SetActive(false);
                    }
                }
            }
        }

        //--------- Unity Methods ------
        struct Piece
        {
            public RectTransform rt;
            public Image img;
            public Vector2 pos, vel;
            public float spin, angle, flip, age, delay;
        }

        Piece[] _pieces;
        bool _running;
        float _time;

        public void Play()
        {
            var area = ((RectTransform)transform).rect;
            for (int pieceIndex = 0; pieceIndex < _pieces.Length; pieceIndex++)
            {
                ref var piece = ref _pieces[pieceIndex];
                bool left = pieceIndex % 2 == 0;
                piece.pos = new Vector2(area.width * (left ? -0.46f : 0.46f), area.height * -0.26f);
                float speed = Random.Range(1900f, 2900f);
                float angle = Random.Range(62f, 84f) * Mathf.Deg2Rad;
                piece.vel = new Vector2(Mathf.Cos(angle) * speed * (left ? 1f : -1f), Mathf.Sin(angle) * speed);
                piece.spin = Random.Range(-540f, 540f);
                piece.angle = Random.Range(0f, 360f);
                piece.flip = Random.Range(6f, 14f);
                piece.age = 0f;
                piece.delay = Random.Range(0f, 0.25f);
                piece.img.color = colors[Random.Range(0, colors.Length)];
                piece.rt.gameObject.SetActive(false);
            }
            _time = 0f;
            _running = true;
        }
    }
}
