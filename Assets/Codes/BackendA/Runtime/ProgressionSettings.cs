using System;
using UnityEngine;

namespace CookAndRun.Progression
{
    /// <summary>
    /// 챕터/상품 데이터 설정이며 이미지나 UI 에셋이 아니다. 관리자가 Resources/ProgressionSettings.asset을 읽는다.
    /// 파일이 없으면 아래 기본값으로 실행한다. 필요하면 프론트/팀이 Create > CookAndRun > Progression Settings로 생성한다.
    /// 챕터 규칙은 관리자 초기화 때 복사되므로 값을 수정한 뒤 Play를 다시 시작한다.
    /// </summary>
    [CreateAssetMenu(menuName = "CookAndRun/Progression Settings")]
    public sealed class ProgressionSettings : ScriptableObject
    {
        /// <summary>새 게임/재시작 시 보유금. 확정값은 0원.</summary>
        public int initialWallet = 0;
        /// <summary>손실로 음수가 된 잔액도 기록한다. 상점에서는 가격 이상의 잔액이 있어야 구매할 수 있다.</summary>
        public bool allowNegativeWallet = true;
        /// <summary>챕터 제한 시간(초). 프론트의 표시용 타이머와 별도로 감소시키지 않는다.</summary>
        [Min(1)] public float chapterDuration = 180f;
        /// <summary>이전 기획의 CH 1~5 목표 정산 수익. 호환용 데이터이며 현재 클리어 판정에는 사용하지 않는다.</summary>
        public int[] chapterTargets = { 20000, 30000, 45000, 60000, 80000 };
        /// <summary>이전 기획의 CH 5 정확도. 통계 호환용이며 현재 통과 조건이 아니다.</summary>
        [Range(0, 100)] public int finalAccuracyPercent = 80;
        // 실제 가격이 미정이므로 기본 목록은 비워 둔다. 가격이 정해지면 여기에 등록한다.
        public ShopItemDefinition[] shopItems = Array.Empty<ShopItemDefinition>();

        public ChapterRules[] BuildRules()
        {
            if (chapterTargets == null || chapterTargets.Length != 5)
                throw new InvalidOperationException("챕터 목표 금액은 CH 1~5의 다섯 개가 필요합니다.");
            var rules = new ChapterRules[5];
            for (int i = 0; i < rules.Length; i++)
                rules[i] = new ChapterRules(i + 1, chapterDuration, chapterTargets[i], i == 4 ? finalAccuracyPercent : 0);
            return rules;
        }
    }

    [Serializable]
    public sealed class ShopItemDefinition
    {
        /// <summary>TryBuy/GetPurchaseLevel/ItemPurchased에서 공유할 고유 키. 상품끼리 중복하거나 변경하지 않는다.</summary>
        public string id;
        /// <summary>프론트가 상품 이름으로 표시할 텍스트. 구매 요청에는 이 값 대신 id를 보낸다.</summary>
        public string displayName;
        /// <summary>프론트 표시용 효과 설명. 실제 조리/번역 효과는 B/프론트가 구매 단계를 읽어 적용한다.</summary>
        [TextArea] public string effectDescription;
        /// <summary>1회 구매 가격(원). 현재 모든 단계에 같은 가격이 적용된다.</summary>
        [Min(0)] public int price;
        /// <summary>최대 구매 횟수/단계. 1이면 한 회차에서 한 번만 구매한다.</summary>
        [Min(1)] public int maxLevel = 1;
    }
}
