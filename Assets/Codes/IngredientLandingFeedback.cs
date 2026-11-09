using CookAndRun.Audio;
using CookAndRun.Feedback;
using UnityEngine;

namespace CookAndRun.Cooking
{
    /// <summary>승인된 조립 재료의 표시만 이동한다. 레시피/패티 재고는 조립 컨트롤러가 즉시 확정한다.</summary>
    public sealed class IngredientLandingFeedback : MonoBehaviour
    {
        Vector3 start, destination, scale;
        Quaternion rotation;
        int ingredient;
        float elapsed;
        bool landed, initialized;
        const float Flight = .22f, Settle = .16f;

        /// <summary>조립 담당: 새 SpriteRenderer의 최종 배치 후 호출. source는 통의 월드 중심, kind는 기존 재료 인덱스다. 복원에는 호출하지 않는다.</summary>
        public void Begin(Vector3 source, int kind)
        {
            start = source; destination = transform.position; scale = transform.localScale;
            rotation = transform.localRotation; ingredient = kind; initialized = true;
            transform.position = source;
            transform.localScale = scale * .45f;
        }

        void Update()
        {
            if (!initialized) return;
            elapsed += GameFeedback.Delta;
            float t = Mathf.Clamp01(elapsed / Flight);
            float arc = Mathf.Min(1.2f, Vector3.Distance(start, destination) * .18f);
            transform.position = Vector3.Lerp(start, destination, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * arc);
            bool sauce = ingredient >= 6 && ingredient <= 8;
            if (t < 1)
            {
                transform.localScale = scale * Mathf.Lerp(.45f, 1, t);
                if (sauce) transform.localScale = Vector3.Scale(scale, new Vector3(Mathf.Lerp(.2f, 1, t), .7f, 1));
                return;
            }
            if (!landed)
            {
                landed = true;
                GameAudio.PlayThrottled(SoundCue.Ingredient, .055f);
                GameFeedback.BurstWorld(GetComponent<SpriteRenderer>().bounds.center,
                    sauce ? new Color(1,.75f,.35f) : new Color(1,.9f,.65f), false, GetComponent<SpriteRenderer>());
            }
            float u = Mathf.Clamp01((elapsed - Flight) / Settle);
            float bounce = Mathf.Sin(u * Mathf.PI * 2) * (1-u);
            float weight = ingredient == 0 ? .18f : ingredient == 9 ? .24f : .10f;
            transform.localScale = Vector3.Scale(scale, new Vector3(1 + bounce * weight, 1 - bounce * weight, 1));
            if (ingredient >= 2 && ingredient <= 5) transform.localRotation = rotation * Quaternion.Euler(0,0,bounce*5);
            if (sauce) transform.localScale = Vector3.Scale(scale, new Vector3(Mathf.Lerp(.75f,1,u), Mathf.Lerp(.55f,1,u),1));
            if (u >= 1) { Restore(); Destroy(this); }
        }

        void Restore()
        {
            if (!initialized) return;
            transform.position = destination; transform.localScale = scale; transform.localRotation = rotation;
        }
        void OnDisable() { Restore(); }
    }
}
