using System;
using System.Collections;
using System.Collections.Generic;
using CookAndRun.Progression;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CookAndRun.Opening
{
    /// <summary>프론트 엔딩: A의 예약을 관찰해 기존 주방에서 연출하고 A에 완료만 요청한다.
    /// 씬에 수동 부착하지 않는다. 보상/클리어 기록을 직접 변경하지 않는다.</summary>
    public sealed class Stage1Ending : MonoBehaviour
    {
        [SerializeField] Stage1EndingSettings settings;
        static Stage1Ending instance;
        int token;
        bool running, skip, captured;
        GameObject canvasRoot, actorRoot;
        Image fade, phone, backdrop, speech;
        Sprite speechSprite;
        Camera view;
        CinemachineBrain brain;
        PlayerMovement movement;
        SpriteRenderer player, actor;
        Animator animator;
        Rigidbody2D body;
        bool brainEnabled, movementEnabled, playerEnabled, animatorEnabled, bodySimulated;
        Vector3 cameraPosition;
        float cameraSize;
        AudioSource sound;
        readonly Dictionary<Canvas,bool> hiddenCanvases = new Dictionary<Canvas,bool>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic() { instance = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if(instance != null)return;
            instance = new GameObject("Stage1Ending").AddComponent<Stage1Ending>();
            DontDestroyOnLoad(instance.gameObject);
        }
        void Update()
        {
            if(!running && GameplayLoadingBridge.IsStage1EndingPending)
            {
                running = true; token = GameplayLoadingBridge.Stage1EndingToken; skip = false;
                settings = settings != null ? settings : Resources.Load<Stage1EndingSettings>("Stage1EndingSettings");
                StartCoroutine(Play());
            }
            if(running && settings != null && settings.allowSpaceSkip && Keyboard.current != null &&
                Keyboard.current.spaceKey.wasPressedThisFrame) Skip();
        }
        /// <summary>프론트 스킵 입력 담당: 재생 중 호출. 인자/반환 없음, 중복은 무해하다.
        /// 주방 로딩은 마친 뒤 A 완료를 한 번 요청한다. 재화/시간을 직접 변경하지 않는다.</summary>
        public void Skip() { if(running)skip = true; }
        bool Current => GameplayLoadingBridge.IsStage1EndingPending && GameplayLoadingBridge.Stage1EndingToken == token;
        IEnumerator Play()
        {
            try
            {
                if(settings == null || settings.characterFrames == null || settings.characterFrames.Length != 12 ||
                    Array.Exists(settings.characterFrames, s => s == null) || settings.phoneBefore == null || settings.phoneAfter == null)
                { Debug.LogError("Stage1Ending: 필수 참조 누락. 기존 클리어 결과로 연결합니다."); yield break; }
                BuildUI();
                yield return Animate(settings.fadeSeconds, t => SetFade(t));
                SetFade(1);
                if(!Current || !GameplayLoadingBridge.ReturnToStage1EndingKitchen(token))yield break;
                while(Current && (GameplayLoadingBridge.IsSceneLoading || GameplayLoadingBridge.IsTransitionActive))yield return null;
                if(!Current)yield break;
                yield return null;
                if(!Capture())yield break;
                yield return Animate(settings.fadeSeconds, t => SetFade(1-t));
                SetFade(0);
                Bounds bounds = settings.characterFrames[0].bounds;
                foreach(var frame in settings.characterFrames)bounds.Encapsulate(frame.bounds);
                float scale = actor.transform.localScale.x;
                Vector3 target = actor.transform.position + bounds.center * scale;
                target.z = cameraPosition.z;
                float size = Mathf.Max(bounds.extents.y, bounds.extents.x / Mathf.Max(.1f,view.aspect)) * scale * Mathf.Max(1,settings.cameraPadding) / .68f;
                // 상단 말풍선 영역을 비우고 캐릭터 전체를 아래쪽에 담는다.
                target.y += size * .24f;
                yield return Animate(settings.zoomSeconds, t => {
                    float ease = Mathf.SmoothStep(0,1,t);
                    view.transform.position = Vector3.Lerp(cameraPosition,target,ease);
                    view.orthographicSize = Mathf.Lerp(cameraSize,size,ease);
                });
                for(int i=0;i<10 && !skip && Current;i++)
                {
                    actor.sprite = settings.characterFrames[i];
                    float seconds = settings.frameSeconds != null && i<settings.frameSeconds.Length ? settings.frameSeconds[i] : .3f;
                    yield return Animate(seconds,null);
                    if((i==3 || i==6) && !skip && Current)
                    {
                        // 팔 펼치기/하품 동작을 마친 뒤 해당 자세로 대사를 표시한다.
                        speech.GetComponentInChildren<Text>(true).text=i==3 ? settings.joyDialogue : settings.sleepyDialogue;
                        speech.gameObject.SetActive(true);
                        yield return Animate(i==3 ? settings.dialogueSeconds : settings.sleepyDialogueSeconds,null,false);
                        speech.gameObject.SetActive(false);
                    }
                }
                yield return Animate(settings.sleepSeconds,t => actor.sprite = settings.characterFrames[10 +
                    (Mathf.FloorToInt(t*settings.sleepSeconds/Mathf.Max(.01f,settings.sleepFrameSeconds))%2)]);
                if(!skip && Current)
                {
                    yield return Animate(settings.sleepFadeSeconds,t => SetFade(Mathf.SmoothStep(0,1,t)));
                    if(skip || !Current)yield break;
                    backdrop.gameObject.SetActive(true); phone.gameObject.SetActive(true);
                    phone.sprite = settings.phoneBefore;
                    yield return Animate(settings.fadeSeconds,t => SetFade(1-Mathf.SmoothStep(0,1,t)));
                    yield return Animate(settings.phoneQuietSeconds,null);
                    phone.sprite = settings.phoneAfter;
                    if(!skip && settings.notificationSound != null)sound.PlayOneShot(settings.notificationSound);
                    yield return Animate(settings.reviewSeconds,null);
                    yield return Animate(settings.finalFadeSeconds,t => SetFade(t));
                }
                SetFade(1);
            }
            finally { if(running && isActiveAndEnabled && Current)StartCoroutine(CookAndRun.Presentation.SceneTransition.RevealResult(Finish));else Finish(); }
        }
        IEnumerator Animate(float seconds,Action<float> update,bool scaleDuration=true)
        {
            if(scaleDuration)seconds *= Mathf.Max(.01f,settings.durationMultiplier);
            float elapsed=0;
            update?.Invoke(0);
            while(Current && !skip && elapsed<Mathf.Max(0,seconds))
            {
                elapsed+=Time.unscaledDeltaTime; update?.Invoke(Mathf.Clamp01(elapsed/Mathf.Max(.001f,seconds)));
                yield return null;
            }
            update?.Invoke(1);
        }
        bool Capture()
        {
            movement=FindFirstObjectByType<PlayerMovement>(); view=Camera.main;
            player=movement!=null?movement.GetComponent<SpriteRenderer>():null;
            if(player==null || player.sprite==null || view==null)
            { Debug.LogError("Stage1Ending: 주방 플레이어/카메라 누락. 결과로 연결합니다."); return false; }
            cameraPosition=view.transform.position; cameraSize=view.orthographicSize;
            brain=view.GetComponent<CinemachineBrain>(); brainEnabled=brain!=null && brain.enabled;
            movementEnabled=movement.enabled; playerEnabled=player.enabled;
            animator=player.GetComponent<Animator>(); animatorEnabled=animator!=null && animator.enabled;
            body=player.GetComponent<Rigidbody2D>(); bodySimulated=body!=null && body.simulated;
            captured=true;
            if(brain!=null)brain.enabled=false;
            movement.enabled=false;
            if(animator!=null)animator.enabled=false;
            if(body!=null)body.simulated=false;
            bool known=player.sprite.texture.name=="Player_Sprite_0";
            float height=player.bounds.size.y*(known?245f/295f:1);
            Vector3 foot=player.transform.TransformPoint(new Vector3(
                player.sprite.bounds.min.x+player.sprite.bounds.size.x*(known?150f/295f:.5f),
                player.sprite.bounds.min.y+player.sprite.bounds.size.y*(known?32f/295f:0),0));
            actorRoot=new GameObject("EndingChef"); actorRoot.transform.SetParent(transform,false);
            actorRoot.transform.position=foot+(Vector3)settings.actorOffset;
            actorRoot.transform.localScale=Vector3.one*height*100/Mathf.Max(1,settings.referenceHeightPixels)*settings.characterScale;
            actor=actorRoot.AddComponent<SpriteRenderer>(); actor.sprite=settings.characterFrames[0];
            actor.sortingLayerID=player.sortingLayerID; actor.sortingOrder=player.sortingOrder;
            player.enabled=false;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if(canvas.gameObject.scene==movement.gameObject.scene)
                { hiddenCanvases[canvas]=canvas.enabled; canvas.enabled=false; }
            return true;
        }
        void BuildUI()
        {
            canvasRoot=new GameObject("Stage1EndingCanvas",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(transform,false);
            var scaler=canvasRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720); scaler.matchWidthOrHeight=.5f;
            var canvas=canvasRoot.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=32760;
            backdrop=Image("PhoneBackdrop",canvasRoot.transform); backdrop.color=new Color(.06f,.035f,.025f,1);
            backdrop.gameObject.SetActive(false);
            phone=Image("ReviewPhone",canvasRoot.transform); phone.preserveAspect=true;
            float margin=(1-Mathf.Clamp(settings.phoneScreenFraction,.3f,.95f))*.5f;
            phone.rectTransform.anchorMin=Vector2.one*margin; phone.rectTransform.anchorMax=Vector2.one*(1-margin);
            phone.gameObject.SetActive(false);
            speech=Image("EndingSpeech",canvasRoot.transform);
            var texture=Resources.Load<Texture2D>("Opening/SpeechBubble");
            speechSprite=Sprite.Create(texture,new Rect(35,110,texture.width-70,texture.height-250),Vector2.one*.5f,100);
            speech.sprite=speechSprite; speech.raycastTarget=false;
            speech.rectTransform.anchorMin=new Vector2(.06f,.73f);
            speech.rectTransform.anchorMax=new Vector2(.94f,.97f);
            var textRoot=new GameObject("EndingDialogue",typeof(RectTransform),typeof(Text));
            textRoot.transform.SetParent(speech.transform,false);
            var dialogue=textRoot.GetComponent<Text>();
            dialogue.rectTransform.anchorMin=new Vector2(.07f,.24f);
            dialogue.rectTransform.anchorMax=new Vector2(.93f,.88f);
            dialogue.rectTransform.offsetMin=dialogue.rectTransform.offsetMax=Vector2.zero;
            dialogue.font=CookAndRun.Delivery.DeliveryReadableStyle.GameFont;
            dialogue.text=settings.joyDialogue; dialogue.color=new Color(.22f,.1f,.04f);
            dialogue.alignment=TextAnchor.MiddleCenter; dialogue.raycastTarget=false;
            dialogue.resizeTextForBestFit=true; dialogue.resizeTextMinSize=14; dialogue.resizeTextMaxSize=30;
            dialogue.horizontalOverflow=HorizontalWrapMode.Wrap;
            speech.gameObject.SetActive(false);
            fade=Image("EndingFade",canvasRoot.transform); SetFade(0);
            sound=canvasRoot.AddComponent<AudioSource>(); sound.playOnAwake=false; sound.spatialBlend=0;
        }
        static Image Image(string name,Transform parent)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
            var image=go.GetComponent<Image>(); image.rectTransform.anchorMin=Vector2.zero;
            image.rectTransform.anchorMax=Vector2.one; image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;
            return image;
        }
        void SetFade(float alpha) { if(fade!=null)fade.color=new Color(0,0,0,alpha); }
        void Finish()
        {
            if(!running)return;
            if(captured)
            {
                if(player!=null)player.enabled=playerEnabled;
                if(animator!=null)animator.enabled=animatorEnabled;
                if(movement!=null)movement.enabled=movementEnabled;
                if(body!=null)body.simulated=bodySimulated;
                if(view!=null){view.transform.position=cameraPosition;view.orthographicSize=cameraSize;}
                if(brain!=null)brain.enabled=brainEnabled;
            }
            captured=false;
            foreach(var pair in hiddenCanvases)if(pair.Key!=null)pair.Key.enabled=pair.Value;
            hiddenCanvases.Clear();
            if(actorRoot!=null)Destroy(actorRoot);
            if(canvasRoot!=null)Destroy(canvasRoot);
            if(speechSprite!=null)Destroy(speechSprite);
            if(Current)GameplayLoadingBridge.CompleteStage1Ending(token);
            running=false;
        }
        void OnDisable() { StopAllCoroutines(); Finish(); }
    }
}
