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
        Text hpText, nameText, letter;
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

            bool touchUi = owner != null && owner.Touch;
            if (Unit.IsEnemy) BuildEnemyHud(top, touchUi);
            else BuildAllyHud(top, touchUi);
        }

        /// <summary>
        /// 아군 (2026-12-09 증기 계기판 UI): 이름 · 체력 숫자 · 상태이상은 전부 왼쪽 명부(BattleView.BuildRoster)에 있음.
        /// PC는 발밑에 체력 막대(얼굴 띠 포함) · 숫자만 남기고, 터치는 발밑이 손패에 가려지므로 아무것도 두지 않음. 머리 위는 캐릭터 게이지 자리
        /// </summary>
        void BuildAllyHud(float top, bool touchUi)
        {
            HudTop = top + 8f;
            if (touchUi) return;
            float s = BodySize;
            float barW = Mathf.Max(120, s * 1.05f);
            var hpBg = MakeBar("HpBg", transform, new Vector2(s / 2, -14), new Vector2(barW, 12), UIKit.Hex(0x4CD07D), out hpFill, out shieldFill);

            // 체력바 얼굴 띠 (2026-11-29, 아트 가이드): 아군 체력바 자리의 왼쪽 끝에 눈~코 가로 띠, 체력바는 그만큼 짧아짐
            // (전체 폭은 그대로라 옆 전투원과 겹치지 않음). 그림이 없는 전투원은 띠 없이 예전 그대로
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
                UIKit.Place(hpBg, new Vector2(barLeft, -14), new Vector2(barW - stripW - gapW, 12), new Vector2(0, 0.5f));
            }
            else Destroy(plate.gameObject);

            hpText = UIKit.Label("HpText", transform, "", 14, SteamKit.Ink);
            UIKit.Place(hpText.rectTransform, new Vector2(s / 2, -30), new Vector2(220, 18));
            UIKit.AddOutline(hpText, new Color(0, 0, 0, 0.9f), 1f);
        }

        /// <summary>계기 막대: 어두운 궤도 + 채움 + 보호막 + 가는 황동 실선 · 4칸 눈금. 돌려주는 것은 바탕 (가운데 기준으로 놓임)</summary>
        static RectTransform MakeBar(string name, Transform parent, Vector2 pos, Vector2 size, Color fillColor, out Image fill, out Image shield)
        {
            var bg = UIKit.Img(name, parent, null, new Color(SteamKit.Track.r * 0.6f, SteamKit.Track.g * 0.6f, SteamKit.Track.b * 0.6f, 0.92f));
            UIKit.Place(bg.rectTransform, pos, size);
            fill = UIKit.Img("Fill", bg.transform, null, fillColor);
            UIKit.Stretch(fill.rectTransform, 1);
            fill.rectTransform.pivot = new Vector2(0, 0.5f);
            shield = UIKit.Img("Shield", bg.transform, null, new Color(0.75f, 0.95f, 1f, 0.85f));
            UIKit.Stretch(shield.rectTransform, 1);
            shield.rectTransform.pivot = new Vector2(0, 0.5f);
            UIKit.Hairline(bg, 0.7f);
            UIKit.GaugeTicks(bg.rectTransform, 4, 0.4f, 1f);
            return bg.rectTransform;
        }

        // ───────── 적: 머리 위 정보 (2026-12-09, 설계안 04 전투 HUD) ─────────
        // 아래에서 위로: 딱지 줄(약점 · 내성 · 상태이상) → 행동 게이지(가는 황동 막대) → 체력 막대(적색) → 이름 · 체력 숫자 → 기믹 설명 → 공격 예고.
        // PC · 터치 모두 머리 위 (터치는 발밑이 손패에 가려짐). 전부 hud 칸 안에 있어서 딱지가 두 줄이 되면 칸째로 올라감
        RectTransform hud, warn;
        Text warnText;
        Image warnGlow;
        ChipRow chips;
        readonly System.Collections.Generic.List<ChipInfo> chipList = new System.Collections.Generic.List<ChipInfo>();
        float hudBaseY, warnIcon;
        string warnShown;
        /// <summary>행동 게이지가 이 시간(초) 안에 차면 공격 예고를 띄움</summary>
        const float WarnSeconds = 2.5f;

        // 터치 (2026-12-13): 이름표 묶음은 몸이 아니라 따로 둔 층(BattleView.EnemyHudLayer)에 있고, 자리는 BattleView.LayoutEnemyHuds가 서로 겹치지 않게 정해 줌.
        // 몸에 매달려 있지 않아서 흔들리거나 둥실거려도 이름표는 가만히 있고, 다른 적의 몸에 가려지지도 않음
        bool hudFree, traitFolded;
        Vector2 hudSpot;         // 가운데 x · 아래 y (무대 좌표)
        float hudTopMax = 9999f, hudRoom = 9999f;
        /// <summary>딱지가 한 줄일 때의 묶음 높이. 딱지가 한 줄 늘 때마다 HudLine만큼 높아짐</summary>
        public float HudHeight { get; private set; }
        const float HudLine = 41f;
        /// <summary>묶음의 폭: 꼭 필요한 폭 · 공격 예고를 줄이지 않고 다 적을 때의 폭</summary>
        public float HudNarrow { get; private set; }
        public float HudWide { get; private set; }
        /// <summary>몸의 맨 위 높이 (무대 좌표)</summary>
        public float HeadY => HomePos.y - BodySize / 2f + ArtTop;

        /// <summary>적이 이만큼이면 긴 특성 글을 짧은 딱지로 접음 (터치). 적을 누르면 전체 설명 (BattleView.ShowEnemyInfo)</summary>
        public const int FoldTraitAt = 4;

        /// <summary>터치: 그림의 키 (몸 크기의 몇 배, 띄우는 높이 포함). BattleView가 세우기 전에 머리 높이를 가늠할 때 씀</summary>
        public static float HeadPerSize(Unit u)
        {
            if (EnemyArt.Of(u) == null) return 1f;
            var f = EnemyArt.FitOf(u);
            return f.Lift + f.Height;
        }

        /// <summary>터치: 특성 글을 펼친 이름표 묶음의 높이 어림 (딱지 두 줄)</summary>
        public static float HudHeightGuess(Unit u) =>
            196f + (u.Gimmick != Gimmick.None ? Mathf.Ceil(UIKit.TextWidth(Encounters.GimmickDesc(u.Gimmick), UIKit.MinFont) / 270f) * UIKit.MinFont * 1.2f : 0f);

        /// <summary>터치: 이름표 묶음의 자리. x = 가운데, baseY = 아래 끝(보통 머리 바로 위), topMax = 넘지 않을 위 끝, room = 쓸 수 있는 폭 (모두 무대 좌표)</summary>
        public void SetHudSpot(float x, float baseY, float topMax, float room)
        {
            hudSpot = new Vector2(x, baseY);
            hudTopMax = topMax;
            hudRoom = room;
            warnShown = null;
        }

        /// <summary>기믹 적의 특성을 딱지 하나로 줄인 이름 (전체 설명은 Encounters.GimmickDesc)</summary>
        static string GimmickShort(Gimmick g)
        {
            switch (g)
            {
                case Gimmick.Shredder: return "손패 버림";
                case Gimmick.Brander: return "녹슨 낙인";
                case Gimmick.Junk: return "고철 더미";
                case Gimmick.Drain: return "코스트 뺏기";
                case Gimmick.Seal: return "색 봉인";
                case Gimmick.Watcher: return "카드 감시";
                case Gimmick.Leak: return "코스트 누출";
                default: return "";
            }
        }
        string TraitChip => GimmickShort(Unit.Gimmick) + " ?";

        void OnDestroy() { if (hudFree && hud != null) Destroy(hud.gameObject); }

        void BuildEnemyHud(float top, bool touchUi)
        {
            float s = BodySize, k = touchUi ? 1.25f : 1f;
            hudFree = touchUi && owner.EnemyHudLayer != null;
            traitFolded = touchUi && Unit.Gimmick != Gimmick.None && owner.Battle.Enemies.Count >= FoldTraitAt;
            // 2026-12-13 (HIG 최소 11pt): 터치는 이름 · 체력 숫자 · 딱지 · 공격 예고 전부 30. 그만큼 막대 폭도 넓힘 (이름 + 체력 숫자가 한 줄에 들어가게)
            int chipFont = touchUi ? UIKit.MinFont : 12, nameFont = touchUi ? UIKit.MinFont : 16, warnFont = touchUi ? UIKit.MinFont : 14;
            float barW = Mathf.Max(touchUi ? 260f : 156f, s * 1.05f);
            // 이름 · 체력 숫자의 실제 폭을 재서 막대 폭을 정함 (2026-12-13: 어림한 폭이 좁아서 "코스트 흡수기"가 "코스트"로, "훈련용 증기 골렘"이 "훈련용 증기"로 잘렸음)
            float numTouch = UIKit.TextWidth(Unit.MaxHp.ToString(), nameFont, FontStyle.Bold) + 12f;
            if (touchUi) barW = Mathf.Max(barW, UIKit.TextWidth(Unit.Name, nameFont, FontStyle.Bold) + 4f + numTouch);
            if (touchUi) // 약점 · 내성 · 접은 특성 딱지가 되도록 한 줄에 들어가게
            {
                float first = 0f;
                void Add(string t) => first += (first > 0f ? 4f : 0f) + UIKit.TextWidth(t, chipFont, FontStyle.Bold) + chipFont * 0.55f + 1f;
                if (Unit.WeakType != DamageType.None) Add("약 " + DamageTypeName(Unit.WeakType));
                if (Unit.ResistType != DamageType.None) Add("내 " + DamageTypeName(Unit.ResistType));
                if (traitFolded) Add(TraitChip);
                barW = Mathf.Max(barW, Mathf.Min(300f, first));
            }
            hud = UIKit.Rect("Hud", hudFree ? (Transform)owner.EnemyHudLayer : transform);
            UIKit.Place(hud, new Vector2(s / 2, top), new Vector2(barW, 0f), new Vector2(0.5f, 0f));
            hudSpot = new Vector2(HomePos.x, HomePos.y - s / 2f + top);
            HudNarrow = barW;
            hudBaseY = top;

            float y = 6f;
            float chipH = chipFont + 8f, chipW = touchUi ? barW : Mathf.Max(barW, 250f);
            chips = new ChipRow(hud, new Vector2((barW - chipW) / 2f, y + chipH), chipW, chipFont, touchUi ? 3 : 2, true);
            y += chipH + 5f;

            float gh = 5f * k;
            var gBg = UIKit.Img("GaugeBg", hud, null, new Color(SteamKit.Track.r * 0.6f, SteamKit.Track.g * 0.6f, SteamKit.Track.b * 0.6f, 0.92f));
            UIKit.Place(gBg.rectTransform, new Vector2(barW / 2f, y + gh / 2f), new Vector2(barW, gh));
            gaugeFill = UIKit.Img("Gauge", gBg.transform, null, SteamKit.BrassHi);
            UIKit.Stretch(gaugeFill.rectTransform);
            gaugeFill.rectTransform.pivot = new Vector2(0, 0.5f);
            y += gh + 3f;

            float hh = 10f * k;
            MakeBar("HpBg", hud, new Vector2(barW / 2f, y + hh / 2f), new Vector2(barW, hh), SteamKit.Signal, out hpFill, out shieldFill);
            y += hh + 4f;

            float rowH = nameFont + 6f;
            if (hudFree) // 이름표가 다른 적의 몸 위에 있을 수 있어서, 이름 · 체력 뒤를 옅게 어둡게
                UIKit.Place(UIKit.Img("NamePlate", hud, null, new Color(SteamKit.Soot.r, SteamKit.Soot.g, SteamKit.Soot.b, 0.55f)).rectTransform, new Vector2(barW / 2f, y + rowH / 2f), new Vector2(barW, rowH));
            hpText = UIKit.Label("HpText", hud, "", nameFont, SteamKit.SignalHi, TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Place(hpText.rectTransform, new Vector2(barW, y + rowH / 2f), new Vector2(barW, rowH), new Vector2(1f, 0.5f));
            hpText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.AddOutline(hpText, new Color(0, 0, 0, 0.9f), 1.2f);
            nameText = UIKit.Label("Name", hud, Unit.Name, nameFont, SteamKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            // 이름은 체력 숫자(가장 길 때 "12345 +123")를 뺀 폭 안에서, 길면 글자가 줄어듦
            float numW = touchUi ? numTouch : nameFont * (Unit.MaxHp >= 10000 ? 3.4f : Unit.MaxHp >= 1000 ? 2.8f : 2.2f);
            UIKit.Place(nameText.rectTransform, new Vector2(0f, y + rowH / 2f), new Vector2(Mathf.Max(60f, barW - numW), rowH), new Vector2(0f, 0.5f));
            nameText.resizeTextForBestFit = true; nameText.resizeTextMinSize = touchUi ? nameFont : 12; nameText.resizeTextMaxSize = nameFont;
            nameText.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.AddOutline(nameText, new Color(0, 0, 0, 0.9f), 1.2f);
            y += rowH + 2f;

            // 2막 기믹 적: 무엇을 하는지 한두 줄 (길어서 딱지가 아니라 글자로)
            // 터치: 적이 4기 이상이면 딱지로 접고 (traitFolded), 2 ~ 3기면 묶음 폭에 맞춰 여러 줄로 전부 적음
            if (Unit.Gimmick != Gimmick.None && !traitFolded)
            {
                int traitFont = touchUi ? UIKit.MinFont : 12;
                float tw = Mathf.Max(barW, touchUi ? (owner.Battle.Enemies.Count == 1 ? 520f : barW) : 280f);
                var trait = UIKit.Label("Trait", hud, Encounters.GimmickDesc(Unit.Gimmick), traitFont, UIKit.Hex(0xD8B0FF), TextAnchor.LowerCenter);
                UIKit.AddOutline(trait, new Color(0, 0, 0, 0.9f), 1f);
                trait.rectTransform.sizeDelta = new Vector2(tw, 0f);
                float th = touchUi ? trait.preferredHeight : Mathf.Min(trait.preferredHeight, traitFont * 2.6f);
                UIKit.Place(trait.rectTransform, new Vector2(barW / 2f, y), new Vector2(tw, th), new Vector2(0.5f, 0f));
                HudNarrow = tw;
                y += th + 2f;
            }

            // 공격 예고 (설계안: "곧 공격 · 방패 밀치기"): 행동 게이지가 곧 차면 적색 딱지 + 화살 그림이 뜨고 뒤에서 붉은 빛이 맥동
            float wh = warnFont + 12f;
            warnGlow = UIKit.Img("WarnGlow", hud, UIKit.Glow, new Color(SteamKit.Signal.r, SteamKit.Signal.g, SteamKit.Signal.b, 0f));
            UIKit.Place(warnGlow.rectTransform, new Vector2(barW / 2f, y + wh / 2f + 2f), new Vector2(barW * 1.5f, wh * 2.6f));
            warn = SteamKit.Chip(hud, "", SteamKit.Signal, Color.white, warnFont, out warnText);
            warn.anchorMin = warn.anchorMax = Vector2.zero;
            warn.anchoredPosition = new Vector2(0f, y + wh / 2f + 2f);
            warnIcon = wh - 4f;
            var icon = UIKit.Img("Strike", warn, SteamIcons.Get(Glyph.Strike), Color.white);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            icon.rectTransform.pivot = new Vector2(0f, 0.5f);
            icon.rectTransform.sizeDelta = new Vector2(warnIcon - 4f, warnIcon - 4f);
            icon.rectTransform.anchoredPosition = new Vector2(5f, 0f);
            warnText.rectTransform.offsetMin = new Vector2(warnIcon + 2f, 0f);
            warn.gameObject.SetActive(false);
            HudHeight = y + wh;
            if (hudFree)
            {
                float longest = UIKit.TextWidth("곧 공격 · " + Unit.AttackName, warnFont, FontStyle.Bold);
                if (Unit.AoeEvery > 0) longest = Mathf.Max(longest, UIKit.TextWidth("곧 공격 · " + Unit.AoeName, warnFont, FontStyle.Bold));
                if (Unit.Rules != null) foreach (var m in Unit.Rules.Pattern) longest = Mathf.Max(longest, UIKit.TextWidth("곧 공격 · " + m.Name, warnFont, FontStyle.Bold));
                HudWide = Mathf.Max(HudNarrow, longest + warnFont * 0.9f + warnIcon + 4f);
                // 이름표를 눌러도 그 적을 누른 것과 같음 (이름표가 다른 적의 몸 위에 있을 때 엉뚱한 적이 눌리지 않게)
                var tap = UIKit.Img("Tap", hud, null, new Color(0f, 0f, 0f, 0f));
                UIKit.Place(tap.rectTransform, new Vector2(barW / 2f, 0f), new Vector2(barW, y), new Vector2(0.5f, 0f));
                tap.raycastTarget = true;
                tap.gameObject.AddComponent<EnemyHudTap>().View = this;
            }
            y += wh + 6f;
            HudTop = top + y;
        }

        /// <summary>머리 위 표시까지 포함한 맨 위 높이 (이 칸의 아래에서부터)</summary>
        public float HudTop { get; private set; }

        /// <summary>
        /// 캐릭터 전용 게이지(탄약 응집 · 방호 탄창 · 색 진공관)의 가운데. PC는 발밑 (예전 그대로), 터치는 머리 바로 위
        /// (발밑은 커진 손패에 가려짐, 2026-12-07)
        /// </summary>
        public Vector2 GaugeAnchor => owner != null && owner.Touch
            ? HomePos + new Vector2(0, -BodySize * 0.5f + HudTop + 26f)
            : HomePos + new Vector2(0, -BodySize * 0.5f - 74f);

        /// <summary>이 적이 다음에 할 행동의 이름 (전투 규칙 EnemyAct와 같은 순서: 규칙 보스는 정해진 순서, 그 밖에는 N번째마다 광역)</summary>
        static string NextMoveName(Unit u)
        {
            int n = u.Actions + 1;
            var move = u.Rules?.MoveAt(n);
            if (move != null) return move.Name;
            return u.AoeEvery > 0 && n % u.AoeEvery == 0 ? u.AoeName : u.AttackName;
        }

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

        /// <summary>아군에게 걸린 상태이상의 딱지 글자 (왼쪽 명부)</summary>
        public static string AllyStatusLabel(Status s)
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
            if (hpFill != null)
            {
                hpFill.rectTransform.localScale = new Vector3(hpRatio, 1, 1);
                shieldFill.rectTransform.localScale = new Vector3(u.MaxHp > 0 ? Mathf.Clamp01((float)shield / u.MaxHp) : 0f, 1, 1);
            }
            if (gaugeFill != null) gaugeFill.rectTransform.localScale = new Vector3(Mathf.Clamp01(u.Gauge / u.GaugeMax), 1, 1);

            if (u.IsEnemy)
            {
                hpText.text = shield > 0 ? $"{hp} <color=#BFF3FF>+{shield}</color>" : hp.ToString();
                // 딱지: 약점(파랑 바탕) · 내성(테두리만) · 피해 감소 · 상태이상(색 + 남은 초) · 다음 공격 -50%
                chipList.Clear();
                if (u.WeakType != DamageType.None) chipList.Add(ChipInfo.Solid("약 " + DamageTypeName(u.WeakType), UIKit.Hex(0x6BA3E6), UIKit.Hex(0x0E1520)));
                if (u.ResistType != DamageType.None) chipList.Add(ChipInfo.Ghost("내 " + DamageTypeName(u.ResistType), SteamKit.Ink2));
                if (traitFolded) chipList.Add(ChipInfo.Ghost(TraitChip, UIKit.Hex(0xD8B0FF)));
                if (u.Cpu != null) chipList.Add(ChipInfo.Ghost($"피해 감소 {u.Cpu.Cut * 100f:0}%", UIKit.Hex(0x9FE0FF)));
                foreach (var kv in u.Statuses) chipList.Add(ChipInfo.Solid($"{UIKit.StatusName(kv.Key)} {kv.Value:0}초", UIKit.StatusColor(kv.Key)));
                if (u.TubeMarks.Count > 0) chipList.Add(ChipInfo.Solid($"받는 피해 +{(Battle.TubeVuln(u, DamageType.None) - 1.0) * 100:0}%", UIKit.Hex(0xC9A8FF))); // 콜스틴 보라 진공관 (5단계~)
                if (u.AttackHalved) chipList.Add(ChipInfo.Solid("다음 공격 -50%", UIKit.Hex(0xC9A8FF))); // 콜스틴 방전 회로(보라)
                chips.Set(alive ? chipList : null);
                float more = Mathf.Max(0, chips.Lines - 1) * chips.Pitch;
                if (hudFree) // 머리 바로 위. 위쪽 막대나 윗줄 이름표에 닿으면 그만큼 아래로 (자기 머리 위로 겹쳐 내려옴)
                    hud.anchoredPosition = new Vector2(hudSpot.x, Mathf.Min(hudSpot.y, hudTopMax - HudHeight - more) + more) + enter;
                else hud.anchoredPosition = new Vector2(BodySize / 2f, hudBaseY + more);

                // 공격 예고: 게이지가 WarnSeconds 안에 참 (동결이면 멈춰 있으니 띄우지 않음)
                float speed = u.Statuses.ContainsKey(Status.Freeze) ? 0f : u.Statuses.ContainsKey(Status.Shock) ? 0.7f : 1f;
                bool soon = alive && speed > 0f && owner.Battle.Result == BattleResult.None && !owner.Battle.EnemiesHold
                            && (u.GaugeMax - u.Gauge) / speed <= WarnSeconds;
                if (warn.gameObject.activeSelf != soon) warn.gameObject.SetActive(soon);
                if (soon)
                {
                    string move = NextMoveName(u), label = "곧 공격 · " + move;
                    if (label != warnShown)
                    {
                        warnShown = label;
                        warnText.text = label;
                        float pad = warnText.fontSize * 0.9f + warnIcon + 2f;
                        // 터치: 옆 적과 나눠 쓰는 폭보다 길면 "곧 방패 밀치기" → "방패 밀치기" (붉은 바탕과 칼 그림은 그대로)
                        if (hudFree && warnText.preferredWidth + pad > hudRoom) warnText.text = "곧 " + move;
                        if (hudFree && warnText.preferredWidth + pad > hudRoom) warnText.text = move;
                        float w = warnText.preferredWidth + pad;
                        warn.sizeDelta = new Vector2(w, warn.sizeDelta.y);
                        warn.anchoredPosition = new Vector2((hud.sizeDelta.x - w) / 2f, warn.anchoredPosition.y);
                    }
                }
                warnGlow.color = new Color(SteamKit.Signal.r, SteamKit.Signal.g, SteamKit.Signal.b, soon ? 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 9f) : 0f);
                float fade = alive ? 1f : 0.4f;
                nameText.color = new Color(SteamKit.Ink.r, SteamKit.Ink.g, SteamKit.Ink.b, fade);

                targetRing.gameObject.SetActive(u.Alive && owner.Battle.Target == u);
                if (targetRing.gameObject.activeSelf)
                {
                    if (targetOnGround) targetRing.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 5f));
                    else targetRing.rectTransform.localEulerAngles = new Vector3(0, 0, Time.unscaledTime * 40f);
                }
            }
            else if (hpText != null) hpText.text = shield > 0 ? $"{hp}/{u.MaxHp}  <color=#BFF3FF>+{shield}</color>" : $"{hp}/{u.MaxHp}";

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
            if (traitFolded) owner.ShowEnemyInfo(Unit);
        }
    }

    /// <summary>터치: 몸과 따로 떠 있는 적 이름표를 누르면 그 적을 누른 것과 같게 (2026-12-13)</summary>
    public class EnemyHudTap : MonoBehaviour, IPointerClickHandler
    {
        public UnitView View;
        public void OnPointerClick(PointerEventData e) { if (View != null) View.OnPointerClick(e); }
    }

    /// <summary>딱지 하나: 색 바탕 + 어두운 글자 (Solid), 또는 어두운 바탕 + 가는 테두리 + 색 글자 (Ghost: 내성처럼 덜 중요한 것)</summary>
    public struct ChipInfo
    {
        public string Text;
        public Color Bg, Fg;
        public bool Outlined;

        public static ChipInfo Solid(string text, Color bg) => new ChipInfo { Text = text, Bg = bg, Fg = SteamKit.OnBrass };
        public static ChipInfo Solid(string text, Color bg, Color fg) => new ChipInfo { Text = text, Bg = bg, Fg = fg };
        public static ChipInfo Ghost(string text, Color fg) => new ChipInfo { Text = text, Bg = new Color(0.078f, 0.067f, 0.055f, 0.8f), Fg = fg, Outlined = true };
    }

    /// <summary>
    /// 딱지 줄 (SteamKit.Chip을 모아 둔 것, 2026-12-09). 매 프레임 Set으로 목록을 넘기면 글자가 바뀐 딱지만 폭을 다시 재고,
    /// 왼쪽부터 차례로 놓다가 폭을 넘으면 다음 줄로 (maxLines까지, 넘치는 딱지는 숨김). centered면 줄마다 가운데 정렬 (적 머리 위).
    /// 자리 = 부모 좌하단 기준 "첫 줄의 왼쪽 위". firstIndent = 첫 줄만 왼쪽을 비움 (명부: 첫 줄은 얼굴 오른쪽에서 시작)
    /// </summary>
    public sealed class ChipRow
    {
        class Item
        {
            public RectTransform Rt;
            public Image Bg;
            public Text Label;
            public Outline Line;
            public string Text;
            public float W;
            public int LineNo;
            public float X;
        }

        readonly RectTransform root;
        readonly System.Collections.Generic.List<Item> pool = new System.Collections.Generic.List<Item>();
        readonly int font, maxLines;
        readonly float width, firstIndent, chipH;
        readonly bool centered;
        const float Gap = 4f;

        /// <summary>지금 쓰는 줄 수</summary>
        public int Lines { get; private set; }
        /// <summary>줄 간격 (딱지 높이 + 3)</summary>
        public float Pitch => chipH + 3f;

        public ChipRow(Transform parent, Vector2 topLeft, float width, int fontSize, int maxLines, bool centered = false, float firstIndent = 0f)
        {
            root = UIKit.Rect("Chips", parent);
            UIKit.Place(root, topLeft, new Vector2(width, 0f), new Vector2(0f, 1f));
            this.width = width;
            font = fontSize;
            this.maxLines = Mathf.Max(1, maxLines);
            this.centered = centered;
            this.firstIndent = firstIndent;
            chipH = fontSize + 8f;
        }

        Item Make()
        {
            var it = new Item();
            it.Rt = SteamKit.Chip(root, "", Color.white, Color.black, font, out it.Label);
            it.Rt.anchorMin = it.Rt.anchorMax = Vector2.zero;
            it.Bg = it.Rt.GetComponent<Image>();
            it.Line = it.Rt.gameObject.AddComponent<Outline>();
            it.Line.effectDistance = new Vector2(1f, -1f);
            it.Line.enabled = false;
            it.Text = null;
            return it;
        }

        /// <summary>보여 줄 딱지 목록 (null · 빈 목록이면 전부 숨김)</summary>
        public void Set(System.Collections.Generic.List<ChipInfo> list)
        {
            int n = list != null ? list.Count : 0;
            while (pool.Count < n) pool.Add(Make());
            int line = 0, shown = 0;
            float x = firstIndent;
            for (int i = 0; i < n; i++)
            {
                var it = pool[i];
                var c = list[i];
                if (it.Text != c.Text)
                {
                    it.Text = c.Text;
                    it.Label.text = c.Text;
                    it.W = Mathf.Min(width, it.Label.preferredWidth + font * (font >= 24 ? 0.55f : 0.9f)); // 큰 글자(터치)는 좌우 여백 비율을 줄임
                    it.Rt.sizeDelta = new Vector2(it.W, chipH);
                }
                it.Bg.color = c.Bg;
                it.Label.color = c.Fg;
                if (it.Line.enabled != c.Outlined) it.Line.enabled = c.Outlined;
                if (c.Outlined) it.Line.effectColor = new Color(c.Fg.r, c.Fg.g, c.Fg.b, 0.7f);
                // 줄에 안 들어가면 다음 줄로. 줄의 첫 딱지는 넘쳐도 그 줄에 두지만, 들여 쓴 첫 줄(초상 옆)은 통째로 다음 줄로 넘김
                float lineStart = line == 0 ? firstIndent : 0f;
                if (x + it.W > width + 0.5f && (x > lineStart + 0.5f || lineStart > 0.5f)) { line++; x = 0f; }
                bool on = line < maxLines;
                if (it.Rt.gameObject.activeSelf != on) it.Rt.gameObject.SetActive(on);
                if (!on) continue;
                it.LineNo = line;
                it.X = x;
                x += it.W + Gap;
                shown = i + 1;
            }
            for (int i = n; i < pool.Count; i++)
                if (pool[i].Rt.gameObject.activeSelf) pool[i].Rt.gameObject.SetActive(false);
            Lines = shown == 0 ? 0 : pool[shown - 1].LineNo + 1;

            // 자리 잡기 (가운데 정렬이면 줄마다 남는 폭의 절반만큼 밀어 줌)
            int start = 0;
            while (start < shown)
            {
                int end = start;
                while (end + 1 < shown && pool[end + 1].LineNo == pool[start].LineNo) end++;
                float used = pool[end].X + pool[end].W - pool[start].X;
                float shift = centered ? (width - used) / 2f - pool[start].X : 0f;
                for (int i = start; i <= end; i++)
                    pool[i].Rt.anchoredPosition = new Vector2(pool[i].X + shift, -pool[i].LineNo * Pitch - chipH / 2f);
                start = end + 1;
            }
        }
    }
}
