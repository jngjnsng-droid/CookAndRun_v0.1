using CookAndRun.Cooking;
using UnityEngine;

namespace CookAndRun.Stage5
{
    /// <summary>사장 전용 조리 연출. A의 영업 경과 시간을 읽어 자세/음식만 복원하며 조리 모델·재고·주문은 사용하지 않는다.</summary>
    public sealed class Stage5RivalCooking : MonoBehaviour
    {
        SpriteRenderer map, chef;
        Stage5CostumeMotion motion;
        KitchenCookingConfig art;
        readonly SpriteRenderer[] patties = new SpriteRenderer[4], grillSmoke = new SpriteRenderer[4];
        readonly SpriteRenderer[] baskets = new SpriteRenderer[2], frySmoke = new SpriteRenderer[2];
        readonly Sprite[][] fryFrames = { new Sprite[8], new Sprite[8] };
        readonly float[] stations = { .90f, .73f, .50f, .90f, .73f, .26f, .08f };
        readonly float[] work = { 2, 2, 3.5f, 2, 2, 3, 1.5f };
        readonly float[] arrivals = new float[7], departures = new float[7];
        float startX, feet, speed, cycleSeconds, pattyPlacedAt, pattyCollectedAt, friesPlacedAt, friesCollectedAt;
        const float ActionDelay = .65f, RampSeconds = .18f;

        /// <summary>5번 프론트 설치가 사장 생성 직후 한 번 호출한다. 실제 오른쪽 맵/사장/코스튬과 달리기 속도(월드/초)를 연결한다.
        /// 누락 시 연출을 생성하지 않는다. 공유 이미지와 조리 수치는 읽기만 하고 플레이어 음식은 변경하지 않는다.</summary>
        public void Initialize(SpriteRenderer kitchen, SpriteRenderer actor, Stage5CostumeMotion costume, float runSpeed)
        {
            art = Resources.Load<KitchenCookingConfig>("KitchenCookingConfig");
            if (kitchen == null || actor == null || costume == null || art == null) return;
            map = kitchen; chef = actor; motion = costume;
            feet = chef.transform.position.y; startX = chef.transform.position.x;
            speed = Mathf.Max(.1f, runSpeed * .72f);
            stations[6] = (startX - map.bounds.min.x) / map.bounds.size.x;
            float clock = 0, from = startX;
            for (int i = 0; i < stations.Length; i++)
            {
                float x = map.bounds.min.x + map.bounds.size.x * stations[i];
                clock += Mathf.Abs(x - from) / speed + RampSeconds;
                arrivals[i] = clock;
                float delay = i == 3 ? Mathf.Max(0, pattyPlacedAt + art.cookSeconds - clock)
                    : i == 4 ? Mathf.Max(0, friesPlacedAt + art.cookSeconds * 1.5f - clock) : 0;
                if (i == 0) pattyPlacedAt = clock + ActionDelay;
                if (i == 1) friesPlacedAt = clock + ActionDelay;
                if (i == 3) pattyCollectedAt = clock + delay + ActionDelay;
                if (i == 4) friesCollectedAt = clock + delay + ActionDelay;
                clock += work[i] + delay; departures[i] = clock; from = x;
            }
            cycleSeconds = clock;
            for (int i = 0; i < patties.Length; i++)
            {
                var position = Point(1680 + i * 76, 290);
                patties[i] = Make("Rival Patty " + i, position, 7);
                grillSmoke[i] = Make("Rival Grill Steam " + i, position + Vector3.up * .3f, 8);
            }
            for (int side = 0; side < 2; side++)
            {
                // 주인공 FryerSystem과 동일한 전체 바구니 0~7컷. 별도 감자 합성을 하지 않는다.
                for (int frame = 0; frame < 8; frame++) fryFrames[side][frame] = KitchenFoodSprites.FryerBasket(art, side, frame);
                var position = Point(1450 + side * 100, 330);
                baskets[side] = Make("Rival Fry Basket " + side, position, 7);
                baskets[side].sprite = fryFrames[side][0];
                baskets[side].flipX = true; // 반대 방향의 검정 주방에 맞춰 같은 바구니를 좌우 반전한다.
                baskets[side].transform.localScale = new Vector3(map.bounds.size.x * 96 / 2048 / baskets[side].sprite.bounds.size.x,
                    map.bounds.size.y * 112 / 682 / baskets[side].sprite.bounds.size.y, 1);
                frySmoke[side] = Make("Rival Fry Steam " + side, position + Vector3.up * .45f, 8);
            }
            RenderFood(0, false);
        }

        SpriteRenderer Make(string name, Vector3 position, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sortingLayerID = map.sortingLayerID;
            renderer.sortingOrder = order; renderer.enabled = false; return renderer;
        }
        Vector3 Point(float x, float y) => new Vector3(map.bounds.min.x + map.bounds.size.x * x / 2048,
            map.bounds.min.y + map.bounds.size.y * y / 682, 0);
        static void Fit(SpriteRenderer renderer, float width)
        {
            if (renderer.sprite != null) renderer.transform.localScale = Vector3.one * (width / renderer.sprite.bounds.size.x);
        }

        /// <summary>5번 프론트가 매 프레임 A의 사장 진행 초(Session.RivalElapsedSeconds)/조리 목표 초/진행 완료 여부를 전달한다.
        /// 로딩·일시정지에는 호출하지 않는다. 같은 시간은 같은 자세와 음식으로 복원되어 씬 복귀에도 이어진다.
        /// 사장 진행도/승패/음식 재고는 변경하지 않는다.</summary>
        public void Refresh(double elapsedSeconds, double cookingSeconds, bool complete)
        {
            if (chef == null || cycleSeconds <= 0) return;
            float time = (float)(System.Math.Max(0, elapsedSeconds) % cycleSeconds);
            bool delivering = elapsedSeconds >= cookingSeconds;
            if (delivering)
            {
                float exitStart = Pose((float)(cookingSeconds % cycleSeconds), out _);
                float exit = map.bounds.min.x + map.bounds.size.x * .08f;
                float duration = Mathf.Abs(exitStart - exit) / speed + RampSeconds;
                float progress = Mathf.Clamp01((float)(elapsedSeconds - cookingSeconds) / duration);
                chef.transform.position = new Vector3(Mathf.Lerp(exitStart, exit, Ease(progress, duration)), feet, chef.transform.position.z);
                chef.enabled = !complete && progress < 1; motion.Working = false;
            }
            else
            {
                float x = Pose(time, out bool working);
                chef.transform.position = new Vector3(x, feet, chef.transform.position.z);
                chef.enabled = !complete; motion.Working = working;
            }
            RenderFood(time, !delivering && !complete);
        }

        // 신고 후 도움 가속이 끝난 사장의 접근 종료 위치를 예측한다. 조리 끝에서는 카드 대기 중 위치를 유지한다.
        internal float RefereeMeetingX(double elapsed, double cookingSeconds) =>
            Pose((float)(System.Math.Min(elapsed, cookingSeconds) % cycleSeconds), out _);

        float Pose(float time, out bool working)
        {
            float previousEnd = 0, previousX = startX;
            for (int i = 0; i < stations.Length; i++)
            {
                float x = map.bounds.min.x + map.bounds.size.x * stations[i];
                if (time < arrivals[i])
                {
                    working = false;
                    float duration = arrivals[i] - previousEnd;
                    return Mathf.Lerp(previousX, x, Ease((time - previousEnd) / duration, duration));
                }
                if (time < departures[i]) { working = true; return x; }
                previousEnd = departures[i]; previousX = x;
            }
            working = false; return startX;
        }
        // 직원도 사장과 동일한 설비 방문/대기 리듬을 사용하되, 옆자리와 다른 순서에서 빈손으로 작업한다.
        internal float HelperPosition(double elapsed, out bool working)
        {
            float x = Pose((float)((elapsed + cycleSeconds * .32f) % cycleSeconds), out working);
            return Mathf.Clamp(x + map.bounds.size.x * .035f, map.bounds.min.x + map.bounds.size.x * .08f,
                map.bounds.max.x - map.bounds.size.x * .06f);
        }
        static float Ease(float t, float duration)
        {
            t = Mathf.Clamp01(t);
            float ramp = Mathf.Min(.25f, RampSeconds / Mathf.Max(.01f, duration));
            if (t < ramp) return t * t / (2 * ramp * (1 - ramp));
            if (t > 1 - ramp) return 1 - (1 - t) * (1 - t) / (2 * ramp * (1 - ramp));
            return (t - ramp * .5f) / (1 - ramp);
        }

        void RenderFood(float time, bool cooking)
        {
            bool grillOn = cooking && time >= pattyPlacedAt && time < pattyCollectedAt;
            float age = time - pattyPlacedAt;
            for (int i = 0; i < patties.Length; i++)
            {
                patties[i].enabled = grillOn;
                patties[i].sprite = age >= art.cookSeconds ? art.cookedPatty : age >= art.cookSeconds * .5f ? art.halfPatty : art.rawPatty;
                Fit(patties[i], art.pattyWidth);
                Steam(grillSmoke[i], grillOn && age < art.cookSeconds, time, .20f);
            }
            bool fryOn = cooking && time >= friesPlacedAt && time < friesCollectedAt;
            float fryAge = time - friesPlacedAt, cook = Mathf.Max(.01f, art.cookSeconds * 1.5f);
            int frame = !fryOn ? 0 : fryAge >= cook ? 7 : 1 + Mathf.Min(5, (int)(fryAge / cook * 6));
            for (int i = 0; i < baskets.Length; i++)
            {
                baskets[i].enabled = true; baskets[i].sprite = fryFrames[i][frame];
                Steam(frySmoke[i], fryOn && fryAge < cook, time, .25f);
            }
        }
        void Steam(SpriteRenderer renderer, bool visible, float time, float width)
        {
            renderer.enabled = visible;
            renderer.sprite = (int)(time * 4) % 2 == 0 ? art.smokeA : art.smokeB;
            renderer.color = new Color(1, 1, 1, .45f + Mathf.Sin(time * 4) * .1f); Fit(renderer, width);
        }
        void OnDestroy()
        {
            foreach (var side in fryFrames) foreach (var sprite in side) if (sprite != null) Destroy(sprite);
        }
    }
}
