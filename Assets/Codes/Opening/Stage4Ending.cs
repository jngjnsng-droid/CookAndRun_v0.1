using System;
using System.Collections;
using System.Collections.Generic;
using CookAndRun.Presentation;
using CookAndRun.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Opening
{
    /// <summary>프론트 4번 엔딩. A의 성공 예약만 관찰하고 종료 시 완료 요청만 한다. 원본 씬/게임 캐릭터는 수정하지 않는다.</summary>
    public sealed class Stage4Ending : MonoBehaviour
    {
        // 31번은 에디터 프리뷰용 예약 레이어이므로 실제 Game View 연출에는 사용하지 않는다.
        const int PresentationLayer=30;
        static Stage4Ending instance;
        Stage4EndingSettings settings;
        int token=-1,sceneHandle;
        bool running,skip,finishing;
        GameObject world,ui;
        Camera view;
        SpriteRenderer backdrop,chef,rival,boss;
        Image fade;
        CutsceneSkipRing skipRing;
        StageCutsceneDialogue dialogue;
        Material spriteMaterial;

        Bounds backgroundBounds;
        readonly Dictionary<Canvas,bool> canvases=new Dictionary<Canvas,bool>();
        readonly Dictionary<Camera,bool> cameras=new Dictionary<Camera,bool>();
        readonly Dictionary<AudioSource,float> music=new Dictionary<AudioSource,float>();
        readonly List<AudioSource> pausedSounds=new List<AudioSource>();
        /// <summary>프론트/테스트 읽기: 현재 연출 단계. 구독 없이 새 화면에서 읽으며 게임 진행 변경에는 사용하지 않는다.</summary>
        public string Phase { get; private set; }="Idle";
        bool Current => GameplayLoadingBridge.IsStage4EndingPending && GameplayLoadingBridge.Stage4EndingToken==token;
        bool Active => Current && !skip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic(){instance=null;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(instance!=null)return;
            instance=new GameObject("Stage4Ending").AddComponent<Stage4Ending>();DontDestroyOnLoad(instance.gameObject);
        }
        void Update()
        {
            if(running && (SceneManager.GetActiveScene().handle!=sceneHandle || !Current))
            { StopAllCoroutines();Finish(Current);return; }
            if(!running && GameplayLoadingBridge.IsStage4EndingPending && !GameplayLoadingBridge.IsSceneLoading && !GameplayLoadingBridge.IsTransitionActive)
            {
                token=GameplayLoadingBridge.Stage4EndingToken;sceneHandle=SceneManager.GetActiveScene().handle;
                skip=false;running=true;
                settings=Resources.Load<Stage4EndingSettings>("Stage4EndingSettings");StartCoroutine(Play());
            }
            if (skipRing != null && skipRing.PollWhile(running && Current && !skip && !finishing)) Skip();
        }
        /// <summary>프론트/테스트 담당: 재생 중 즉시 스킵을 요청할 때 호출. 인자/반환 없음, 재생 전·종료 후는 무시한다.
        /// 예약 동작을 중단하고 기존 결과 경로에 한 번만 완료를 요청한다. 시간/재화를 화면에서 변경하지 않는다.</summary>
        public void Skip()
        {
            if (!running || skip || finishing) return;
            skip = true;
            SetFade(1);
            if (skipRing != null) skipRing.SetVisible(false);
        }
        bool ValidAssets()=>settings!=null && settings.park!=null && settings.office!=null &&
            Valid(settings.chef,8) && Valid(settings.secretary,8) && Valid(settings.boss,6);
        static bool Valid(Sprite[] frames,int count)=>frames!=null && frames.Length==count && !Array.Exists(frames,f=>f==null);
        IEnumerator Play()
        {
            try
            {
                if(!ValidAssets()) { Debug.LogError("Stage4Ending: 필수 엔딩 에셋 누락. 기존 결과로 복구합니다.",this);yield break; }
                Capture();Build();
                Phase="Entry";
                yield return Wait(settings.fadeSeconds,t=>
                {
                    float cover=Mathf.SmoothStep(0,1,t);
                    SetFade(cover);
                    CookAndRun.Presentation.SceneTransition.CoverMusic(cover);
                });
                if (Active)
                {
                    ShowPark();
                    yield return Fade(1,0,settings.fadeSeconds);
                    if (Active)
                    {
                        CookAndRun.Presentation.SceneTransition.RevealCoveredMusic();
                        yield return Story();
                    }
                }
                if(Current)
                {
                    finishing=true;SetFade(1);
                    yield return CookAndRun.Presentation.SceneTransition.RevealResult(()=>Finish(true));
                }
            }
            finally { if(running)Finish(Current); }
        }
        void Capture()
        {
            foreach(var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {canvases[c]=c.enabled;c.enabled=false;}
            foreach(var c in FindObjectsByType<Camera>(FindObjectsSortMode.None))cameras[c]=c.enabled;
            foreach(var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if(!source.isPlaying)continue;
                if(source.loop)music[source]=source.volume;
                else {source.Pause();pausedSounds.Add(source);}
            }
        }
        void Build()
        {
            world=new GameObject("Stage4EndingWorld");world.transform.SetParent(transform,false);
            var cameraObject=new GameObject("Stage4EndingCamera");cameraObject.transform.SetParent(world.transform,false);
            view=cameraObject.AddComponent<Camera>();view.enabled=false;view.orthographic=true;
            view.cullingMask=1<<PresentationLayer;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=Color.black;view.depth=100;
            view.transform.position=new Vector3(0,0,-10);view.orthographicSize=5;
            // 조명 없는 전용 레이어에서도 원본 색을 유지한다. URP의 기본 Lit 재질은 주방 조명에 의존한다.
            spriteMaterial=new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            backdrop=Visual("Stage4EndingBackdrop",null,0);chef=Visual("Stage4EndingChef",settings.chef[0],2);
            rival=Visual("Stage4EndingSecretary",settings.secretary[0],2);boss=Visual("Stage4EndingBoss",settings.boss[0],2);
            ui=CanvasRoot("Stage4EndingCanvas");
            CutsceneOverlay.CreateImage("InputBlocker",ui.transform).color=Color.clear;
            dialogue = new StageCutsceneDialogue(ui.transform, "Stage4EndingSpeech", "Stage4EndingDialogue");
            fade=CutsceneOverlay.CreateImage("Stage4EndingFade",ui.transform);SetFade(0);
            // Overlay와 카메라 기반 캡처 모두 같은 연출 레이어를 렌더한다.
            foreach(var child in ui.GetComponentsInChildren<Transform>(true))child.gameObject.layer=PresentationLayer;
            skipRing = CutsceneSkipRing.Create((RectTransform)ui.transform, CookAndRun.Delivery.DeliveryReadableStyle.GameFont);
        }
        static GameObject CanvasRoot(string name)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Canvas));
            var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=32760;
            var scaler=go.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            go.AddComponent<GraphicRaycaster>();return go;
        }
        SpriteRenderer Visual(string name,Sprite sprite,int order)
        {
            var go=new GameObject(name);go.layer=PresentationLayer;go.transform.SetParent(world.transform,false);
            var renderer=go.AddComponent<SpriteRenderer>();renderer.sharedMaterial=spriteMaterial;renderer.sprite=sprite;renderer.sortingOrder=order;renderer.flipX=false;return renderer;
        }
        void SetBackground(Sprite sprite)
        {
            backdrop.sprite=sprite;backdrop.transform.localScale=Vector3.one*(10/sprite.bounds.size.y);backgroundBounds=backdrop.bounds;
        }
        Vector3 Point(Vector2 p)=>new Vector3(Mathf.Lerp(backgroundBounds.min.x,backgroundBounds.max.x,p.x),Mathf.Lerp(backgroundBounds.min.y,backgroundBounds.max.y,p.y),0);
        void ShowPark()
        {
            foreach(var pair in cameras)if(pair.Key!=null)pair.Key.enabled=false;
            view.enabled=true;view.tag="MainCamera";
            SetBackground(settings.park);boss.enabled=false;
            chef.transform.localScale=Vector3.one*settings.parkChefHeight;
            rival.transform.localScale=Vector3.one*settings.parkSecretaryHeight;
            chef.transform.position=Point(settings.parkChefFeet);
            rival.transform.position=Point(settings.parkSecretaryFeet);
            view.orthographicSize=settings.parkViewSize;
            view.transform.position=Point(settings.parkFocus)+Vector3.back*10;
        }
        void ShowOffice()
        {
            SetBackground(settings.office);boss.enabled=true;
            chef.sprite=settings.chef[0];rival.sprite=settings.secretary[7];boss.sprite=settings.boss[0];
            // 원본 비서 8번만 오른쪽을 본다. 1~7번은 왼쪽, 주인공은 오른쪽, 앉은 대표는 왼쪽이다.
            rival.flipX=false;
            chef.transform.localScale=Vector3.one*settings.officeChefHeight;
            rival.transform.localScale=Vector3.one*settings.officeSecretaryHeight;
            boss.transform.localScale=Vector3.one*settings.officeBossHeight;
            chef.transform.position=Point(settings.officeChefFeet);
            rival.transform.position=Point(settings.officeSecretaryFeet);
            boss.transform.position=Point(settings.officeBossFeet);
            view.orthographicSize=Mathf.Max(5,backgroundBounds.size.x/(2*Mathf.Max(.1f,view.aspect)));
            view.transform.position=new Vector3(0,0,-10);
        }
        IEnumerator Wait(float seconds,Action<float> sample=null)
        {
            if(!Active)yield break;
            float elapsed=0;sample?.Invoke(0);
            while(Active && elapsed<Mathf.Max(0,seconds))
            {
                if(!GameplayLoadingBridge.IsSystemMenuOpen){elapsed+=Time.unscaledDeltaTime;sample?.Invoke(Mathf.Clamp01(elapsed/Mathf.Max(.001f,seconds)));}
                yield return null;
            }
            if(Active)sample?.Invoke(1);
        }
        IEnumerator Fade(float from,float to,float seconds)=>Wait(seconds,t=>SetFade(Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,t))));
        void SetFade(float alpha){if(fade!=null)fade.color=new Color(0,0,0,alpha);}
        void Music(float fraction){foreach(var pair in music)if(pair.Key!=null)pair.Key.volume=pair.Value*fraction;}
        IEnumerator Line(SpriteRenderer actor,Sprite[] frames,int frame,string text,StagePortrait portrait)
        {
            if(!Active)yield break;
            actor.sprite=frames[frame-1];
            dialogue.Show(text,portrait,actor==boss?"라이벌 대표":actor==rival?"비서":"버거 셰프");
            Vector3 feet=actor.transform.position;
            bool struggle=actor==rival && Phase=="Park" && frame==2;
            yield return Wait(Mathf.Clamp(text.Length/12f,2.5f,4),t=> {
                if(struggle)actor.transform.position=feet+Vector3.right*(Mathf.Sin(t*Mathf.PI*6)*.025f);
            });
            actor.transform.position=feet;dialogue.Show(null);
        }
        IEnumerator Story()
        {
            Phase="Park";
            yield return Line(rival,settings.secretary,2,"야! 이것 좀 풀어!",StagePortrait.SecretaryShout);
            yield return Line(rival,settings.secretary,2,"배달도 끝났잖아. 뭘 더 어쩌려고?",StagePortrait.SecretaryShout);
            yield return Line(chef,settings.chef,2,"배달만 방해한 게 아니잖아요.",StagePortrait.DeliveryQuestioning);
            yield return Line(chef,settings.chef,2,"어젯밤 우리 가게 재료를 망쳐놓은 것도 당신이죠?",StagePortrait.DeliveryQuestioning);
            if(!Active)yield break;
            rival.sprite=settings.secretary[2];yield return Wait(.5f);
            yield return Line(rival,settings.secretary,4,"그래, 내가 했다!",StagePortrait.SecretaryDefiance);
            yield return Line(rival,settings.secretary,4,"그냥 빈손으로 돌아갔다간 대표한테 한 소리 들을 게 뻔했으니까!",StagePortrait.SecretaryDefiance);
            yield return Line(chef,settings.chef,3,"그것도 대표가 시킨 일이에요?",StagePortrait.DeliverySuspicious);
            yield return Line(rival,settings.secretary,4,"아니! 재료 건은 내가 알아서 한 거야.",StagePortrait.SecretaryDefiance);
            if(!Active)yield break;
            rival.sprite=settings.secretary[4];yield return Wait(.6f);
            yield return Line(rival,settings.secretary,6,"……그러니까 대표한텐 말하지 마.",StagePortrait.SecretaryAverted);
            yield return Wait(.4f);
            Phase="Demand";
            yield return Line(chef,settings.chef,1,"이대로 넘어갈 생각은 없어요.",StagePortrait.DeliveryDetermined);
            yield return Line(chef,settings.chef,6,"당신네 대표가 있는 곳으로 안내해요.",StagePortrait.DeliveryDetermined);
            yield return Line(rival,settings.secretary,7,"뭐? 거길 직접 가겠다고?",StagePortrait.SecretaryStartled);
            yield return Line(chef,settings.chef,1,"네. 직접 이야기해야겠어요.",StagePortrait.DeliveryDetermined);
            yield return Line(chef,settings.chef,6,"앞장서요.",StagePortrait.DeliveryDetermined);
            yield return Line(rival,settings.secretary,6,"하… 진짜 일이 꼬이네.",StagePortrait.SecretaryAverted);
            if(!Active)yield break;
            rival.sprite=settings.secretary[7];yield return Wait(1);
            Phase="OfficeTransition";
            yield return Wait(settings.fadeSeconds,t=>{SetFade(t);Music(1-t);});
            if(!Active)yield break;
            ShowOffice();yield return Fade(1,0,settings.fadeSeconds);yield return Wait(.8f);
            Phase="Office";
            yield return Line(boss,settings.boss,2,"그 꼴은 뭐냐?",StagePortrait.BossReprimand);
            yield return Line(boss,settings.boss,2,"일 하나 제대로 못 하더니, 손님까지 데려왔군.",StagePortrait.BossReprimand);
            yield return Line(chef,settings.chef,2,"이 사람이 어젯밤 우리 가게에 들어와 재료를 망쳐놨어요.",StagePortrait.DeliveryQuestioning);
            yield return Line(chef,settings.chef,2,"오늘은 배달까지 방해했고요.",StagePortrait.DeliveryQuestioning);
            yield return Line(boss,settings.boss,2,"재료까지 건드렸다고?",StagePortrait.BossReprimand);
            yield return Line(boss,settings.boss,2,"쓸데없는 짓을 했군.",StagePortrait.BossReprimand);
            yield return Line(rival,settings.secretary,8,"……젠장.",StagePortrait.SecretaryResentful);
            yield return Line(chef,settings.chef,1,"더는 이런 식으로 장사를 방해하게 두지 않을 거예요.",StagePortrait.DeliveryDetermined);
            yield return Line(boss,settings.boss,3,"그래서? 여기까지 찾아와서 뭘 어쩌겠다는 거지?",StagePortrait.BossSneer);
            Phase="Challenge";
            yield return Line(chef,settings.chef,7,"정정당당하게 실력으로 승부해요.",StagePortrait.DeliveryDetermined);
            yield return Line(chef,settings.chef,7,"제가 이기면, 더 이상 우리 가게를 건드리지 마세요.",StagePortrait.DeliveryDetermined);
            yield return Wait(.5f);
            yield return Line(boss,settings.boss,3,"너 같은 애송이가 날 이길 수 있을 거라고 생각하는 건가?",StagePortrait.BossSneer);
            if(!Active)yield break;
            boss.sprite=settings.boss[3];yield return Wait(.6f);
            boss.sprite=settings.boss[4];yield return Wait(.4f);
            yield return Line(boss,settings.boss,6,"좋다. 원하던 바다.",StagePortrait.BossAcceptsChallenge);
            yield return Line(boss,settings.boss,6,"기왕이면 모두가 보는 방송에서 겨루지.",StagePortrait.BossAcceptsChallenge);
            yield return Line(boss,settings.boss,6,"네 실력을 제대로 보여줄 좋은 기회 아닌가?",StagePortrait.BossAcceptsChallenge);
            yield return Line(chef,settings.chef,8,"좋아요. 그 약속, 잊지 마세요.",StagePortrait.DeliveryDetermined);
            if(!Active)yield break;
            Phase="FinalHold";boss.sprite=settings.boss[4];yield return Wait(1.5f);
            Phase="FinalFade";yield return Wait(settings.fadeSeconds,t=>{SetFade(t);Music(0);});
        }
        void Finish(bool complete)
        {
            if(!running)return;
            running=false;finishing=true;
            bool accepted=complete && Current;
            Cleanup();
            if(accepted)accepted=GameplayLoadingBridge.CompleteStage4Ending(token);
            Phase=accepted?"Finished":"Cancelled";
            finishing=false;
        }
        void Cleanup()
        {
            foreach(var pair in cameras)if(pair.Key!=null)pair.Key.enabled=pair.Value;cameras.Clear();
            foreach(var pair in canvases)if(pair.Key!=null)pair.Key.enabled=pair.Value;canvases.Clear();
            Music(1);music.Clear();
            foreach(var source in pausedSounds)if(source!=null)source.UnPause();pausedSounds.Clear();
            if(world!=null){world.SetActive(false);Destroy(world);}
            if(ui!=null){ui.SetActive(false);Destroy(ui);}
            if(spriteMaterial!=null)Destroy(spriteMaterial);
        }
        void OnDisable(){StopAllCoroutines();Finish(Current);Cleanup();CookAndRun.Presentation.SceneTransition.RevealCoveredMusic();}
        void OnDestroy(){if(instance==this)instance=null;}
    }
}
