using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>전장에 서 있는 아군/적 한 명. 아트 대신 원형 토큰으로 표시.</summary>
    public class UnitView : MonoBehaviour, IPointerClickHandler
    {
        public Unit Unit;
        public Vector2 HomePos;
        public float BodySize;
        /// <summary>그려진 몸의 맨 위 높이 (이 칸의 아래에서부터). SD는 머리 장식 끝, 토큰은 BodySize. 이름은 이 위에 뜸</summary>
        public float ArtTop { get; private set; }

        BattleView owner;
        RectTransform rt;
        Image body, bodyRing, hpFill, shieldFill, gaugeFill, targetRing, hitFlash;
        Text hpText, nameText, statusText, extraText, letter;
        Vector2 shake, enter;
        float flash;

        // SD 그림 (2026-11-23): 그림이 있는 아군은 원형 토큰 대신 4등신 SD가 서 있음 (CharacterArt)
        Image art;
        Sprite idleSprite;
        string pose;          // 지금 잠깐 보이는 동작 (null = 대기)
        float poseUntil;
        bool poseHeld;        // 필살기 · 리더 스킬 동작: 끝날 때까지 다른 동작으로 안 바뀜
        /// <summary>SD 캐릭터 키 = 토큰 크기 × 이 값</summary>
        const float ArtHeightPerSize = 1.75f;
        /// <summary>적 그림의 크기 · 띄우는 높이 (EnemyArt, 2026-12-04). 아군은 쓰지 않음</summary>
        EnemyArt.Fit enemyFit;
        /// <summary>대상 표시가 발밑의 납작한 고리인지 (그림이 있는 적). 원형 토큰은 예전처럼 몸을 두르고 돎</summary>
        bool targetOnGround;

        public RectTransform Rt => rt;

        public static UnitView Create(BattleView owner, Transform parent, Unit u, Vector2 pos, float size)
        {
            var rt = UIKit.Rect("Unit_" + u.Name, parent);
            UIKit.Place(rt, pos, new Vector2(size, size));
            var v = rt.gameObject.AddComponent<UnitView>();
            v.owner = owner;
            v.rt = rt;
            v.Unit = u;
            v.HomePos = pos;
            v.BodySize = size;
            v.Build();
            return v;
        }

        void Build()
        {
            var col = UIKit.Hex(Unit.Rgb);
            float s = BodySize;

            targetRing = UIKit.Img("TargetRing", transform, UIKit.Ring, new Color(1f, 0.35f, 0.3f, 0.9f));
            UIKit.Place(targetRing.rectTransform, new Vector2(s / 2, s / 2), new Vector2(s * 1.3f, s * 1.3f));
            targetRing.gameObject.SetActive(false);

            var shadow = UIKit.Img("Shadow", transform, UIKit.Glow, new Color(0, 0, 0, 0.6f));
            UIKit.Place(shadow.rectTransform, new Vector2(s / 2, 4), new Vector2(s * 1.2f, s * 0.3f));

            body = UIKit.Img("Body", transform, UIKit.Circle, col);
            UIKit.Stretch(body.rectTransform);
            body.raycastTarget = Unit.IsEnemy;
            bodyRing = UIKit.Img("Ring", transform, UIKit.Ring, new Color(1, 1, 1, 0.35f));
            UIKit.Stretch(bodyRing.rectTransform);

            letter = UIKit.Label("Letter", transform, Unit.Name.Substring(0, 1), (int)(s * 0.42f), new Color(1, 1, 1, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(letter.rectTransform);

            hitFlash = UIKit.Img("Flash", transform, UIKit.Circle, new Color(1, 1, 1, 0));
            UIKit.Stretch(hitFlash.rectTransform);

            // 그림이 있으면 토큰을 숨기고 SD를 발바닥 기준으로 세움. 이름은 머리 위로
            float top = s;
            idleSprite = Unit.IsEnemy ? EnemyArt.Of(Unit) : CharacterArt.Sd(Unit.Id, "idle");
            if (idleSprite != null && Unit.IsEnemy)
            {
                // 적 그림 (2026-12-04, EnemyArt): 그림에 맞게 잘라 둔 한 장을 발바닥 기준으로 세움. 키는 아군 SD와 같은 비율(토큰 × 1.75),
                // 날아다니는 것은 조금 작게 띄움. 누르면 대상 지정이 되게 그림이 클릭을 받음
                enemyFit = EnemyArt.FitOf(Unit);
                float h = s * enemyFit.Height, w = h * idleSprite.rect.width / Mathf.Max(1f, idleSprite.rect.height);
                float maxW = s * EnemyArt.MaxWidthPerSize;
                if (w > maxW) { h *= maxW / w; w = maxW; }
                art = UIKit.Img("Art", transform, idleSprite, Color.white);
                UIKit.Place(art.rectTransform, new Vector2(s / 2, 2 + s * enemyFit.Lift), new Vector2(w, h), new Vector2(0.5f, 0f));
                art.preserveAspect = true;
                art.raycastTarget = true;
                body.enabled = bodyRing.enabled = letter.enabled = hitFlash.enabled = false;
                top = s * enemyFit.Lift + h;
                // 대상 표시 (2026-12-04 사용자 지적: 몸 전체를 두르는 굵은 빨간 원이 그림을 가림) → 발밑에 납작한 가는 고리 + 옅은 붉은 빛.
                // 그림보다 먼저 만들어져 있어서 그림 뒤에 깔림. 날아다니는 적은 그림자 자리(땅)에 깔림. 납작해서 돌리지 않고 숨쉬듯 커졌다 작아짐 (Update)
                float ringW = Mathf.Clamp(w * 0.95f, s * 1.1f, s * 2.2f), ringH = ringW * 0.26f;
                targetRing.sprite = UIKit.RingThin;
                targetRing.color = new Color(1f, 0.4f, 0.32f, 0.95f);
                UIKit.Place(targetRing.rectTransform, new Vector2(s / 2, 2 + ringH * 0.3f), new Vector2(ringW, ringH));
                var ringGlow = UIKit.Img("TargetGlow", targetRing.transform, UIKit.Glow, new Color(1f, 0.3f, 0.25f, 0.28f));
                UIKit.Stretch(ringGlow.rectTransform, -ringH * 0.15f);
                targetOnGround = true;
            }
            else if (idleSprite != null)
            {
                float bodyH = s * ArtHeightPerSize;
                float canvas = bodyH * CharacterArt.SdCanvas / CharacterArt.SdBodyHeight;
                art = UIKit.Img("Art", transform, idleSprite, Color.white);
                UIKit.Place(art.rectTransform, new Vector2(s / 2, 2), new Vector2(canvas, canvas), new Vector2(0.5f, CharacterArt.SdFeetY / CharacterArt.SdCanvas));
                art.preserveAspect = true;
                body.enabled = bodyRing.enabled = letter.enabled = hitFlash.enabled = false;
                // 이름은 실제로 그려진 맨 위(모자 · 머리 장식) 바깥에 (2026-11-23: 키 기준으로 두면 모자에 겹쳤음)
                float feetFrac = CharacterArt.SdFeetY / CharacterArt.SdCanvas;
                top = Mathf.Max(bodyH, 2f + (CharacterArt.SdTopFraction(idleSprite) - feetFrac) * canvas);
            }
            ArtTop = top;

            nameText = UIKit.Label("Name", transform, Unit.Name, 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(nameText.rectTransform, new Vector2(s / 2, top + 16), new Vector2(220, 24));
            UIKit.AddOutline(nameText, new Color(0, 0, 0, 0.9f), 1.5f);

            float barW = Mathf.Max(120, s * 1.05f);
            var hpBg = UIKit.Img("HpBg", transform, null, new Color(0, 0, 0, 0.7f));
            UIKit.Place(hpBg.rectTransform, new Vector2(s / 2, -14), new Vector2(barW, 12));
            hpFill = UIKit.Img("Hp", hpBg.transform, null, Unit.IsEnemy ? UIKit.Hex(0xE5484D) : UIKit.Hex(0x4CD07D));
            UIKit.Stretch(hpFill.rectTransform, 1);
            hpFill.rectTransform.pivot = new Vector2(0, 0.5f);
            shieldFill = UIKit.Img("Shield", hpBg.transform, null, new Color(0.75f, 0.95f, 1f, 0.85f));
            UIKit.Stretch(shieldFill.rectTransform, 1);
            shieldFill.rectTransform.pivot = new Vector2(0, 0.5f);
            // 황동 계기판 테마 (2026-12-04): 체력 막대에 황동 실선 + 4칸 눈금
            UIKit.Hairline(hpBg, 0.7f);
            UIKit.GaugeTicks(hpBg.rectTransform, 4, 0.4f, 1f);

            // 체력바 얼굴 띠 (2026-11-29, 아트 가이드): 아군 체력바 자리의 왼쪽 끝에 눈~코 가로 띠, 체력바는 그만큼 짧아짐
            // (전체 폭은 그대로라 옆 전투원과 겹치지 않음). 그림이 없는 전투원은 띠 없이 예전 그대로
            if (!Unit.IsEnemy)
            {
                const float stripW = 52f, stripH = 13f, gapW = 3f;
                var plate = UIKit.Img("StripPlate", transform, null, new Color(0, 0, 0, 0.85f));
                plate.raycastTarget = false;
                var strip = CharacterArt.FaceStrip(transform, Unit.Id, new Vector2(stripW, stripH));
                if (strip != null)
                {
                    float left = s / 2 - barW / 2;
                    UIKit.Place(plate.rectTransform, new Vector2(left - 1, -14), new Vector2(stripW + 2, stripH + 2), new Vector2(0, 0.5f));
                    UIKit.Place(strip, new Vector2(left, -14), new Vector2(stripW, stripH), new Vector2(0, 0.5f));
                    float barLeft = left + stripW + gapW;
                    UIKit.Place(hpBg.rectTransform, new Vector2(barLeft, -14), new Vector2(barW - stripW - gapW, 12), new Vector2(0, 0.5f));
                }
                else Destroy(plate.gameObject);
            }

            hpText = UIKit.Label("HpText", transform, "", 14, Color.white);
            UIKit.Place(hpText.rectTransform, new Vector2(s / 2, -30), new Vector2(220, 18));
            UIKit.AddOutline(hpText, new Color(0, 0, 0, 0.9f), 1f);

            if (Unit.IsEnemy)
            {
                var gBg = UIKit.Img("GaugeBg", transform, null, new Color(0, 0, 0, 0.7f));
                UIKit.Place(gBg.rectTransform, new Vector2(s / 2, -46), new Vector2(barW, 8));
                gaugeFill = UIKit.Img("Gauge", gBg.transform, null, UIKit.Hex(0xFFA43A));
                UIKit.Stretch(gaugeFill.rectTransform, 1);
                gaugeFill.rectTransform.pivot = new Vector2(0, 0.5f);
            }

            statusText = UIKit.Label("Status", transform, "", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(statusText.rectTransform, new Vector2(s / 2, Unit.IsEnemy ? -64 : -48), new Vector2(260, 20));
            UIKit.AddOutline(statusText, new Color(0, 0, 0, 0.9f), 1f);

            extraText = UIKit.Label("Extra", transform, "", 15, UIKit.Hex(0xFFD36B), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(extraText.rectTransform, new Vector2(s / 2, top + 38), new Vector2(240, 20));
            UIKit.AddOutline(extraText, new Color(0, 0, 0, 0.9f), 1f);

            if (owner != null && owner.Touch) HudAboveHead(top);
        }

        /// <summary>
        /// 터치 조작 (2026-12-07 사용자 요청): 캐릭터가 크게 · 아래로 서서 하반신이 손패에 가려지므로,
        /// 발밑에 있던 체력 막대 · 얼굴 띠 · 체력 숫자 · 행동 게이지 · 상태 글자를 머리 위로 올리고 그 위에 이름 · 추가 글자를 둠. 글자도 조금 키움
        /// </summary>
        void HudAboveHead(float top)
        {
            float lift = top + 74f; // 발밑 묶음(-64 ~ -8)이 머리 바로 위(top + 10 ~)에 오게
            foreach (RectTransform c in transform)
            {
                if (c == nameText.rectTransform || c == extraText.rectTransform) continue;
                if (c.anchoredPosition.y < 0f) c.anchoredPosition += new Vector2(0f, lift);
            }
            nameText.rectTransform.anchoredPosition = new Vector2(BodySize / 2f, lift + 14f);
            extraText.rectTransform.anchoredPosition = new Vector2(BodySize / 2f, lift + 38f);
            nameText.fontSize = 22;
            hpText.fontSize = 17;
            statusText.fontSize = 18;
            extraText.fontSize = 18;
            HudTop = lift + 50f;
            if (!Unit.IsEnemy)
            {
                // 아군은 이름 · HP 바 · 상태를 전부 터치 화면 왼쪽 전투원 목록에 모아 보여 줌 (2026-12-07 사용자 요청).
                // 머리 위에 올렸던 묶음은 숨김 (글자 · 막대는 계속 갱신되므로 StatusLabel은 그대로 읽힘). 캐릭터 게이지는 머리 바로 위로
                foreach (RectTransform c in transform)
                    if (c != art?.rectTransform && c.anchoredPosition.y > top) c.gameObject.SetActive(false);
                HudTop = top + 8f;
            }
        }

        /// <summary>머리 위 표시까지 포함한 맨 위 높이 (이 칸의 아래에서부터). 터치일 때만 씀</summary>
        public float HudTop { get; private set; }

        /// <summary>
        /// 캐릭터 전용 게이지(탄약 응집 · 방호 탄창 · 색 진공관)의 가운데. PC는 발밑 (예전 그대로), 터치는 머리 위 표시 바로 위
        /// (발밑은 커진 손패에 가려짐, 2026-12-07)
        /// </summary>
        public Vector2 GaugeAnchor => owner != null && owner.Touch
            ? HomePos + new Vector2(0, -BodySize * 0.5f + HudTop + 26f)
            : HomePos + new Vector2(0, -BodySize * 0.5f - 74f);

        public void SetExtra(string text) => extraText.text = text;

        /// <summary>머리 위에 보이는 상태이상 글자 (감전 · 동결 · 표적 …). 터치 화면의 왼쪽 상태 칸이 모아서 보여 줌</summary>
        public string StatusLabel => statusText != null ? statusText.text : "";

        static string DamageTypeName(DamageType t)
        {
            switch (t)
            {
                case DamageType.Slash: return "참격";
                case DamageType.Burn: return "소각";
                case DamageType.Pierce: return "관통";
                case DamageType.Blunt: return "타격";
                default: return "";
            }
        }

        static string AllyStatusLabel(Status s)
        {
            switch (s)
            {
                case Status.Shock: return "감전 코스트+1";
                case Status.Freeze: return "동결 카드 불가";
                case Status.Corrode: return "부식 피해+20%";
                default: return "균열 피해+10%";
            }
        }

        /// <summary>토큰 테두리 색 (null이면 원래 옅은 흰색). 카스틸 포신 예열 맥동이 매 프레임 정함 (2026-11-28). SD 그림이 있으면 테두리가 꺼져 있어 보이지 않음</summary>
        public void SetRingColor(Color? c)
        {
            if (bodyRing != null) bodyRing.color = c ?? new Color(1, 1, 1, 0.35f);
        }

        public bool HasArt => art != null;
        /// <summary>SD 그림 Image (없으면 null). 캐릭터 Fx가 같은 자리 · 크기로 윤곽 빛을 깔 때 씀 (2026-11-29, CastilFx 포신 예열)</summary>
        public Image ArtImage => art;

        /// <summary>
        /// SD 동작을 잠깐 보여 주고 대기로 돌아감. SD 동작은 cast_attack · cast_skill · hit 세 가지뿐 (2026-11-27).
        /// 필살기 · 리더 스킬도 cast_skill을 쓰고, hold=true면 그 시간 동안 다른 동작이 끊지 못함. 공격 그림이 없으면 스킬 그림, 그것도 없으면 대기 그대로
        /// </summary>
        public void Pose(string name, float seconds, bool hold = false)
        {
            if (art == null || !(owner.Impacts?.ShownAlive(Unit) ?? Unit.Alive)) return;
            if (name != "hit" && !GameSettings.Current.sdCastPose) return; // 설정: SD 시전 동작 끔 (맞는 동작은 그대로, 2026-12-01)
            if (poseHeld && Time.unscaledTime < poseUntil) return;
            if (name == "cast_attack" && CharacterArt.Sd(Unit.Id, name) == null) name = "cast_skill";
            if (CharacterArt.Sd(Unit.Id, name) == null) return;
            pose = name;
            poseHeld = hold;
            poseUntil = Time.unscaledTime + seconds;
        }

        public void Hit(float strength)
        {
            flash = 1f;
            float shakeScale = GameSettings.ShakeScale; // 설정: 타격 흔들림 (2026-12-01)
            if (shakeScale > 0f) StartCoroutine(Shake(strength * shakeScale));
            if (!Unit.IsEnemy) Pose("hit", 0.35f);
        }

        public void Lunge(Vector2 dir)
        {
            StartCoroutine(LungeRoutine(dir));
        }

        /// <summary>자리에서 offset만큼 떨어진 곳에서 미끄러져 들어옴 (다음 웨이브의 적)</summary>
        public void EnterFrom(Vector2 offset, float seconds)
        {
            enter = offset;
            rt.anchoredPosition = HomePos + offset;
            StartCoroutine(EnterRoutine(offset, seconds));
        }

        IEnumerator EnterRoutine(Vector2 offset, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                enter = offset * (1f - UIKit.EaseOutCubic(t / seconds));
                yield return null;
            }
            enter = Vector2.zero;
        }

        IEnumerator Shake(float strength)
        {
            for (float t = 0; t < 0.18f; t += Time.unscaledDeltaTime)
            {
                shake = Random.insideUnitCircle * strength * (1f - t / 0.18f);
                yield return null;
            }
            shake = Vector2.zero;
        }

        IEnumerator LungeRoutine(Vector2 dir)
        {
            for (float t = 0; t < 0.22f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.Sin(t / 0.22f * Mathf.PI);
                shake = dir * 40f * k;
                yield return null;
            }
            shake = Vector2.zero;
        }

        void Update()
        {
            var u = Unit;
            if (u == null || owner == null) return; // 플레이 중 스크립트 리로드로 전투 참조가 사라진 경우 (PlayModeReloadGuard가 플레이를 다시 시작함)
            // 체력 · 보호막 · 쓰러짐은 이펙트가 닿는 순간에 바뀜 (ImpactGate, 2026-11-28). 계산은 이미 끝나 있음
            var gate = owner.Impacts;
            int hp = gate != null ? gate.ShownHp(u) : u.Hp;
            int shield = gate != null ? gate.ShownShield(u) : u.Shield;
            bool alive = gate != null ? gate.ShownAlive(u) : u.Alive;
            float hpRatio = u.MaxHp > 0 ? (float)hp / u.MaxHp : 0;
            hpFill.rectTransform.localScale = new Vector3(hpRatio, 1, 1);
            shieldFill.rectTransform.localScale = new Vector3(u.MaxHp > 0 ? Mathf.Clamp01((float)shield / u.MaxHp) : 0f, 1, 1);
            hpText.text = shield > 0 ? $"{hp}/{u.MaxHp}  <color=#BFF3FF>+{shield}</color>" : $"{hp}/{u.MaxHp}";
            if (gaugeFill != null) gaugeFill.rectTransform.localScale = new Vector3(Mathf.Clamp01(u.Gauge / u.GaugeMax), 1, 1);

            if (u.IsEnemy)
            {
                string traits = (u.Cpu != null ? $"<color=#9FE0FF>피해 감소 {u.Cpu.Cut * 100f:0}%</color> " : "")
                              + (u.Gimmick != Gimmick.None ? $"<color=#D8B0FF>{Encounters.GimmickDesc(u.Gimmick)}</color> " : "")
                              + (u.WeakType != DamageType.None ? $"<color=#FFB0A0>약점 {DamageTypeName(u.WeakType)}</color> " : "")
                              + (u.ResistType != DamageType.None ? $"<color=#A0B4C8>내성 {DamageTypeName(u.ResistType)}</color> " : "");
                statusText.text = (traits.Length > 0 ? $"<size=12>{traits}</size>" : "") + string.Join(" ", u.Statuses.Select(kv =>
                    $"<color=#{ColorUtility.ToHtmlStringRGB(UIKit.StatusColor(kv.Key))}>{UIKit.StatusName(kv.Key)}{kv.Value:0}</color>"))
                    + (u.AttackHalved ? " <color=#C9A8FF>다음 공격 -50%</color>" : ""); // 콜스틴 방전 회로(보라)
                targetRing.gameObject.SetActive(u.Alive && owner.Battle.Target == u);
                if (targetRing.gameObject.activeSelf)
                {
                    if (targetOnGround) targetRing.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 5f));
                    else targetRing.rectTransform.localEulerAngles = new Vector3(0, 0, Time.unscaledTime * 40f);
                }
            }
            else // 아군: 적이 건 상태이상 (감전 = 카드 코스트 +1, 동결 = 카드 사용 불가, 부식 = 받는 피해 +20%, 균열 = +10%)
            {
                statusText.text = (owner.Battle.IsCpuMarked(u) ? $"<color=#9FE0FF>표적 코스트+{Battle.CpuMarkCostUp}</color> " : "") // CPU 표적 (2026-11-30)
                    + (u.Statuses.Count == 0 ? "" : string.Join(" ", u.Statuses.Select(kv =>
                    $"<color=#{ColorUtility.ToHtmlStringRGB(UIKit.StatusColor(kv.Key))}>{AllyStatusLabel(kv.Key)}</color>")));
            }

            flash = Mathf.Max(0, flash - Time.unscaledDeltaTime * 5f);
            hitFlash.color = new Color(1, 1, 1, flash * 0.7f);

            var c = UIKit.Hex(u.Rgb);
            body.color = alive ? c : new Color(0.25f, 0.25f, 0.27f, 0.6f);
            if (art != null)
            {
                // 그림: 쓰러지면 대기 그림을 어둡게 (전투 불능 그림 없음), 동작 시간이 끝나면 대기. 맞으면 붉게 번쩍. 대기 중에는 숨쉬듯 살짝 늘었다 줄었다
                if (pose != null && Time.unscaledTime >= poseUntil) { pose = null; poseHeld = false; }
                var sprite = alive && pose != null ? CharacterArt.Sd(u.Id, pose) : idleSprite;
                if (art.sprite != sprite) art.sprite = sprite;
                // 쓰러진 적은 어둡고 반투명하게 (예전 토큰과 같은 느낌), 맞으면 붉은 기가 돌았다 돌아옴 (아군보다 옅게)
                art.color = !alive ? (u.IsEnemy ? new Color(0.3f, 0.3f, 0.33f, 0.55f) : new Color(0.6f, 0.6f, 0.65f, 1f))
                    : Color.Lerp(Color.white, u.IsEnemy ? new Color(1f, 0.6f, 0.55f) : new Color(1f, 0.45f, 0.45f), flash);
                float breath = alive && pose == null ? Mathf.Sin(Time.unscaledTime * 2.2f + HomePos.x) * 0.012f : 0f;
                art.rectTransform.localScale = new Vector3(1f - breath * 0.5f, 1f + breath, 1f);
                // 날아다니는 적은 예전 토큰처럼 위아래로 둥실거림
                var hover = u.IsEnemy && enemyFit.Hover && alive ? new Vector2(0, Mathf.Sin(Time.unscaledTime * 2f + HomePos.x) * 5f) : Vector2.zero;
                rt.anchoredPosition = HomePos + shake + enter + hover;
                return;
            }
            var bob = alive ? new Vector2(0, Mathf.Sin(Time.unscaledTime * 2f + HomePos.x) * 4f) : Vector2.zero;
            rt.anchoredPosition = HomePos + shake + bob + enter;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (Unit.IsEnemy && Unit.Alive) owner.Battle.Target = Unit;
        }
    }
}
