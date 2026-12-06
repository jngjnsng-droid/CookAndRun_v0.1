using System;
using UnityEngine;

namespace CookAndRun.Presentation
{
    /// <summary>프론트 편집용 선택 화면 소개. pages 순서대로 표시하며 상점 설명은 shop 페이지 뒤에 추가한다.
    /// 문구/아이콘 구분만 저장하며 가격·목표금액·해금 상태를 판정하지 않는다.</summary>
    [CreateAssetMenu(menuName="CookAndRun/Stage Introduction Content")]
    public sealed class StageIntroductionContent : ScriptableObject
    {
        public string tourTitle="우리의 다음 목적지";
        [TextArea] public string tourBody="주방을 나서면, 더 넓은 세상이 기다려요!";
        [Min(.1f)] public float outwardSeconds=3.2f, returnSeconds=2.6f;
        [Min(0)] public float farEndPause=.5f;
        public Page[] pages;
        [Serializable] public sealed class Page
        {
            public string id,title;
            [TextArea(2,6)] public string body;
            public string buttonLabel="다음";
            public Motif motif;
        }
        public enum Motif { Stages, Wallet, Shop, Journey }
    }
}
