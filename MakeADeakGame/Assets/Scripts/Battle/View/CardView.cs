using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>카드 한 장의 화면 표현. 위치는 BattleView가 정한 목표로 부드럽게 따라감.</summary>
    public class CardView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerDownHandler, IPointerUpHandler
    {
        public enum Mode { Hidden, Hand, Dragging, Flying }

        public static readonly Vector2 Size = new Vector2(160, 228);
        /// <summary>카드 위 얼굴 핀 지름 (2026-11-29)</summary>
        public const float PinSize = 38f;

        public CardInstance Card;
        public Mode State = Mode.Hidden;
        public Vector2 TargetPos;
        public float TargetScale = 1f;
        public float TargetRot;
        public float Delay;            // 손에 들어오기 전 대기 (연속 드로우 연출용)
        public float FlyScale = 1f;    // Flying 상태에서 코루틴이 정하는 크기

        BattleView owner;
        RectTransform rt;
        CanvasGroup group;
        GameObject face;
        Image back, border, dim, noCostBand, glow;
        PressureGauge costGauge;
        Image costBadge, costArrow; // 코스트 증감 표시 (2026-12-15): 압력계 오른쪽 위의 빨간 ▲ (오름) · 초록 ▼ (내림)
        Text nameText, ownerText, tagText, epiText, waitText;
        RectTransform waitRoot;
        Image waitHand; // 코스트 대기 막의 경계에 놓이는 바늘 (2026-12-15)
        Color costRingColor;
        Outline borderOutline;
        RectTransform costCircle;
        float flip = 1f;              // 가로 스케일 (뒤집기 연출)
        bool faceUp = true;
        bool dragged;
        bool pendingGlow;
        Color glowBase;               // 바깥 빛의 원래 색 (카드 색). 맥동이 끝나면 이 색으로 되돌림
        bool heatOn;
        RectTransform arcLayer;

        /// <summary>
        /// 손에 있는 동안 바깥 빛을 이 색으로 (알파 0이면 끔). 카스틸 포신 예열 맥동 (CastilFx가 매 프레임 정함, 2026-11-28).
        /// 강화 대기 반짝임이 있으면 그쪽이 먼저. 손을 떠나면 원래 색으로 돌아감
        /// </summary>
        [System.NonSerialized] public Color HeatGlow;
        /// <summary>HeatGlow가 켜져 있는 동안 바깥 빛의 크기 (카드 크기 배수, 원래 1.6). 카스틸 맥동이 매 프레임 정함</summary>
        [System.NonSerialized] public float HeatGlowScale = 1.6f;

        public RectTransform Rt => rt;

        /// <summary>코스트 원 바로 뒤에 깔리는 자리 (로제타 압력 조절로 0이 된 카드의 밸브 고리). 처음 부를 때 만듦</summary>
        public RectTransform CostBackLayer()
        {
            if (costBack != null) return costBack;
            costBack = UIKit.Rect("CostBack", face.transform);
            UIKit.Place(costBack, CostLocalPos, new Vector2(42, 42)); // 42 = 밸브 고리(RosettaFx)가 기준으로 삼는 크기 (코스트 원 그림은 CostSize)
            costBack.SetSiblingIndex(costCircle.GetSiblingIndex());
            return costBack;
        }
        RectTransform costBack;

        /// <summary>NO COST 띠 색 (null이면 원래 빨강). 로제타가 0으로 만든 카드는 금빛</summary>
        public void SetNoCostColor(Color? c) => noCostBand.color = c ?? new Color(0.85f, 0.12f, 0.15f, 0.92f);

        /// <summary>카드 원화 영역(위쪽 55%)만 보이게 자르는 자리. 카스틸 포신 예열 중인 피해 카드의 불티 · 탄 궤적이 여기 그려짐 (2026-11-29) (처음 부를 때 만듦)</summary>
        public RectTransform ArcLayer()
        {
            if (arcLayer != null) return arcLayer;
            arcLayer = UIKit.Rect("Arcs", face.transform);
            UIKit.Place(arcLayer, new Vector2(80, Size.y * 0.45f + 2f), new Vector2(Size.x - 8f, Size.y * 0.55f - 6f), new Vector2(0.5f, 0f));
            arcLayer.gameObject.AddComponent<RectMask2D>();
            return arcLayer;
        }

        public static CardView Create(BattleView owner, Transform parent, CardInstance card)
        {
            var rt = UIKit.Rect("Card_" + card.Def.Name, parent);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Size;
            var v = rt.gameObject.AddComponent<CardView>();
            v.owner = owner;
            v.rt = rt;
            v.Card = card;
            v.Build();
            return v;
        }

        /// <summary>
        /// 전투 밖(파티 고르기 화면 카드 설명)에서 보여 줄 카드 (2026-11-23). 전투에서 보이는 카드와 같은 모양,
        /// 코스트는 기본값. 입력을 받지 않고 손패처럼 위치를 따라가지도 않음 (owner 없음)
        /// </summary>
        public static CardView CreatePreview(Transform parent, CardDef def, float scale)
        {
            var v = Create(null, parent, new CardInstance { Def = def, Zone = Zone.Deck });
            v.State = Mode.Flying;          // Update가 크기만 FlyScale로 맞춤
            v.FlyScale = scale;
            v.rt.localScale = new Vector3(scale, scale, 1f);
            v.SetRaycast(false);            // 스크롤을 막지 않게
            v.dim.gameObject.SetActive(false);
            v.waitRoot.gameObject.SetActive(false);
            v.waitHand.gameObject.SetActive(false);
            v.noCostBand.gameObject.SetActive(false);
            v.ShowCostOnFullGauge();
            return v;
        }

        void Build()
        {
            group = gameObject.AddComponent<CanvasGroup>();
            var def = Card.Def;
            var col = UIKit.CardColorOf(def.Color);
            var ownerCol = def.IsDerivative ? Color.Lerp(col, Color.white, 0.25f) : UIKit.Hex(OwnerRgb(def.Owner));

            glowBase = col;
            glow = UIKit.Img("Glow", transform, UIKit.Glow, new Color(col.r, col.g, col.b, 0f));
            UIKit.Place(glow.rectTransform, Size / 2f, Size * 1.6f);

            // 테두리 (2026-12-09 증기 계기판 UI): 주인 캐릭터마다 귀퉁이 · 실선이 다른 틀 (SteamKit.CardLook), 색은 카드 색.
            // 바탕은 카드 색을 그을린 띠, 그 위의 명암 든 실선은 원화 위에 얹힘 (아래에서 face 안으로 옮김)
            var frameCol = def.IsDerivative ? Color.Lerp(col, Color.white, 0.35f) : col;
            var look = SteamKit.CardLook(def.Owner);
            border = UIKit.Img("Border", transform, null, Color.Lerp(SteamKit.Soot, frameCol, 0.62f), true);
            UIKit.Stretch(border.rectTransform);
            border.raycastTarget = true;
            var frameLine = SteamKit.Skin(border, look, Color.Lerp(frameCol, Color.white, 0.18f));
            borderOutline = UIKit.AddOutline(border, new Color(1f, 0.85f, 0.3f, 0f), 3f);

            face = UIKit.Rect("Face", transform).gameObject;
            UIKit.Stretch((RectTransform)face.transform);

            // 안쪽 판 · 원화는 틀과 같은 모양으로 잘림 (귀퉁이가 틀 밖으로 삐져나오지 않게)
            var inner = UIKit.Img("Inner", face.transform, SteamKit.Sprites(look).Fill, SteamKit.Panel2, true);
            UIKit.Stretch(inner.rectTransform, 3);

            var art = UIKit.Img("Art", face.transform, UIKit.RoundRect, new Color(ownerCol.r, ownerCol.g, ownerCol.b, def.IsDerivative ? 0.35f : 0.55f), true);
            UIKit.Place(art.rectTransform, new Vector2(80, 148), new Vector2(148, 148));

            var initial = UIKit.Label("Initial", art.transform, def.IsDerivative ? "◆" : OwnerInitial(def.Owner), 96, new Color(1, 1, 1, 0.16f), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(initial.rectTransform);

            var diamondShadow = UIKit.Img("DiamondShadow", face.transform, UIKit.Diamond, new Color(0, 0, 0, 0.55f));
            UIKit.Place(diamondShadow.rectTransform, new Vector2(80, 108), new Vector2(78, 78));
            var diamond = UIKit.Img("Diamond", face.transform, UIKit.Diamond, col);
            UIKit.Place(diamond.rectTransform, new Vector2(80, 110), new Vector2(64, 64));
            var diamondCore = UIKit.Img("DiamondCore", face.transform, UIKit.Diamond, new Color(1, 1, 1, 0.55f));
            UIKit.Place(diamondCore.rectTransform, new Vector2(80, 110), new Vector2(24, 24));

            // 카드 원화 (2026-11-23): 그림이 있으면 카드 전체에 깔고, 색 네모 · 머리글자 · 가운데 마름모는 숨김 (색은 테두리로 보임).
            // 이름 · 주인 글자가 읽히게 아래쪽을 어둡게
            var illust = CharacterArt.Card(def);
            if (illust != null)
            {
                inner.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var pic = UIKit.Img("Illust", inner.transform, illust, Color.white);
                UIKit.Stretch(pic.rectTransform);
                // 2026-11-23: 아래 절반을 딱 끊기게 덮던 것 → 아래 1/4 남짓만, 위로 갈수록 부드럽게 옅어지게 (이름 · 주인 글자 자리만)
                art.gameObject.SetActive(false);
                diamondShadow.gameObject.SetActive(false);
                diamond.gameObject.SetActive(false);
                diamondCore.gameObject.SetActive(false);
            }
            // 이름 띠 (설계안 카드): 아래쪽이 그을음 색으로 스며들고 그 위에 이름 · 주인. 원화가 없는 카드도 같은 띠
            var shade = UIKit.Img("Shade", face.transform, UIKit.FadeUp, new Color(SteamKit.Soot.r, SteamKit.Soot.g, SteamKit.Soot.b, 0.92f));
            UIKit.Place(shade.rectTransform, new Vector2(80, 4), new Vector2(152, 84), new Vector2(0.5f, 0f));
            // 틀의 실선을 원화 · 띠 위로 (글자 · 코스트 원 · 얼굴 핀보다는 아래)
            frameLine.transform.SetParent(face.transform, false);
            UIKit.Stretch(frameLine.rectTransform);

            // 2026-12-13 (HIG 최소 11pt): 터치에서 카드는 1.6배로 놓이므로 (손패 · 메뉴) 카드 위 작은 글자를 13~14 → 19로 (19 × 1.6 = 30). 컴퓨터는 그대로
            bool bigText = MobileUI.Active;
            int small = bigText ? 20 : 13;
            float smallH = bigText ? 24f : 18f;
            noCostBand = UIKit.Img("NoCost", face.transform, null, new Color(0.85f, 0.12f, 0.15f, 0.92f));
            UIKit.Place(noCostBand.rectTransform, new Vector2(80, bigText ? 68 : 66), new Vector2(152, bigText ? 26 : 20));
            var nc = UIKit.Label("Text", noCostBand.transform, "NO COST", bigText ? 20 : 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(nc.rectTransform);

            nameText = UIKit.Label("Name", face.transform, def.Name, 20, SteamKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(nameText.rectTransform, new Vector2(bigText ? 8 : 12, bigText ? 41 : 39), new Vector2(bigText ? 150 : 140, 28), new Vector2(0, 0.5f));
            if (bigText) nameText.horizontalOverflow = HorizontalWrapMode.Overflow; // 터치: 글자를 더 줄일 수 없어서 가장 긴 이름(오버클럭 증기관 147)이 들어가게 칸을 넓힘. 꺾여서 뒷말이 사라지지 않게 (2026-12-13)
            nameText.resizeTextForBestFit = !bigText; nameText.resizeTextMinSize = small; nameText.resizeTextMaxSize = 20; // 긴 이름은 줄어듦 (한 줄)
            nameText.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.AddOutline(nameText, new Color(0, 0, 0, 0.85f), 1.5f);

            ownerText = UIKit.Label("Owner", face.transform, // 터치: 글자가 커져서(20) "파생 · "까지는 카드 폭에 안 들어감 → 하는 일만 적음 (파생 카드는 그림 자리의 ◆로도 구분됨)
                def.OnDrawn != null ? (bigText ? "뽑히면 발동" : "파생 · 뽑히면 발동") : def.IsCopy ? (bigText ? "복사본 · 소멸" : "복사본 · 사용 시 소멸") : def.IsDerivative ? (bigText ? "사용 시 소멸" : "파생 · 사용 시 소멸") : OwnerName(def.Owner), small, SteamKit.Ink3, TextAnchor.MiddleLeft);
            UIKit.Place(ownerText.rectTransform, new Vector2(bigText ? 8 : 12, 18), new Vector2(bigText ? 148 : 140, smallH), new Vector2(0, 0.5f));
            ownerText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // 손패 카드 위 얼굴 핀 (2026-11-29, 아트 가이드 §5): 누구 카드인지 위쪽 가장자리에 둥근 얼굴. 그림이 없으면 이름 첫 글자.
            // 2026-12-09: 둘레에 그 캐릭터의 고리 (SteamKit.PortraitRing, 명부 · 메뉴의 초상과 같은 모양)
            var ownerCh = string.IsNullOrEmpty(def.Owner) ? null : CardLibrary.Character(def.Owner);
            if (ownerCh != null)
            {
                var pin = CharacterArt.Portrait(face.transform, ownerCh, PinSize);
                UIKit.Place(pin, new Vector2(Size.x / 2, Size.y + PinSize * 0.16f), new Vector2(PinSize, PinSize));
                foreach (var g in pin.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                var pinBack = UIKit.Img("PinBack", pin, UIKit.Circle, new Color(0, 0, 0, 0.7f));
                UIKit.Stretch(pinBack.rectTransform, -PinSize * 0.12f);
                pinBack.transform.SetAsFirstSibling();
                SteamKit.PortraitRing(pin, def.Owner, Color.Lerp(UIKit.Hex(ownerCh.Rgb), SteamKit.BrassHi, 0.45f));
            }

            // 코스트 원 = 작은 압력계 (2026-12-11 사용자 요청): 왼쪽 위. 화면 왼쪽 아래의 큰 압력계와 같은 호 · 칸 · 바늘.
            // 2026-12-13 사용자 요청: 숫자 없이 압력계만. 붉은 칸 수가 이 카드의 코스트 (원래 코스트 숫자는 카드 설명창에 있음)
            // 손패에서는 Refresh가 지금 코스트 · 이 카드가 쓸 양 · 모자람 · 코스트 증감을 알림. 손패가 겹쳐도 왼쪽은 가려지지 않음 (예전에는 오른쪽 위)
            costGauge = PressureGauge.CreateMini(face.transform, CostLocalPos, CostSize, (int)BattleConfig.CostSoftCap);
            costCircle = costGauge.Root;
            costRingColor = Color.Lerp(SteamKit.BrassHi, col, 0.25f);
            costGauge.SetRing(costRingColor);
            // 처음 모습: 전투 중에 만든 카드는 지금 코스트 기준 (날아오는 동안에도 맞게), 그 밖에는 가득 찬 압력계 기준
            // 코스트 증감 표시 (2026-12-15 사용자 요청: 카드에 붙은 증가 · 감소 아이콘을 빨강 · 초록으로). 압력계 오른쪽 위에 걸친 작은 원판 + 화살표
            costBadge = UIKit.Img("CostDelta", costCircle, UIKit.Circle, PressureGauge.NeedleUp);
            UIKit.Place(costBadge.rectTransform, new Vector2(CostSize + BadgeSize * 0.42f, CostSize * 0.66f), new Vector2(BadgeSize, BadgeSize)); // 2026-12-15 사용자 요청: 압력계를 가리지 않게 오른쪽 바깥으로
            var badgeEdge = UIKit.Img("Edge", costBadge.transform, UIKit.RingThin, new Color(0f, 0f, 0f, 0.85f));
            UIKit.Stretch(badgeEdge.rectTransform, -1.5f);
            costArrow = UIKit.Img("Arrow", costBadge.transform, CostArrowSprite, Color.white); // 머리가 큰 곧은 화살 (2026-12-15 사용자 요청: 화살 머리를 크게)
            UIKit.Place(costArrow.rectTransform, new Vector2(BadgeSize / 2f, BadgeSize / 2f), new Vector2(BadgeSize * 0.84f, BadgeSize * 0.84f));
            foreach (var g in costBadge.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            costBadge.gameObject.SetActive(false);
            if (owner != null && owner.Battle != null) ApplyCostGauge(owner.Battle, owner.Battle.PayCost(Card));
            else ShowCostOnFullGauge();

            tagText = UIKit.Label("Tag", face.transform, def.IsLeaderCard ? "필살기" : "", small, SteamKit.BrassHi, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(tagText.rectTransform, new Vector2(10, 166), new Vector2(140, smallH), new Vector2(0, 0.5f));
            UIKit.AddOutline(tagText, new Color(0, 0, 0, 0.9f), 1.5f);

            epiText = UIKit.Label("Epi", face.transform, "", small, UIKit.Hex(0xFFE08A), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(epiText.rectTransform, new Vector2(10, def.IsLeaderCard ? (bigText ? 142 : 148) : 166), new Vector2(140, smallH), new Vector2(0, 0.5f));
            UIKit.AddOutline(epiText, new Color(0, 0, 0, 0.9f), 1f);

            // 지금 못 내는 카드: 그림 전체를 그을음 색 막으로 덮어 채도 · 밝기를 낮춤 (틀과 같은 모양)
            dim = UIKit.Img("Dim", face.transform, SteamKit.Sprites(look).Fill, DimBlocked, true);
            UIKit.Stretch(dim.rectTransform);
            // 2026-12-15 사용자 요청: 코스트가 차오르는 동안 어두운 막이 압력계 바늘처럼 돌며 걷힘 (위에서 시계 방향으로 밝은 쪽이 넓어짐).
            // 남은 막 = 아직 모자란 코스트의 비율 (1 − 지금 코스트 ÷ 필요 코스트). 다른 이유로 못 내는 카드는 막 전체
            dim.type = Image.Type.Filled;
            dim.fillMethod = Image.FillMethod.Radial360;
            dim.fillOrigin = (int)Image.Origin360.Top;
            dim.fillClockwise = false;
            dim.fillAmount = 1f;
            // 막이 걷히는 경계선 = 압력계 바늘: 카드 가운데에서 가장자리까지 가는 황동 선
            waitHand = UIKit.Img("WaitHand", face.transform, null, new Color(SteamKit.BrassHi.r, SteamKit.BrassHi.g, SteamKit.BrassHi.b, 0.9f));
            waitHand.raycastTarget = false;
            waitHand.rectTransform.anchorMin = waitHand.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            waitHand.rectTransform.pivot = new Vector2(0.5f, 0f);
            waitHand.rectTransform.anchoredPosition = Vector2.zero;
            waitHand.gameObject.SetActive(false);

            // 카드 쿨타임 (2026-12-09 사용자 요청): 코스트가 모자란 카드는 막 위에 모래시계 + 낼 수 있을 때까지 남은 초
            waitRoot = UIKit.Rect("Wait", face.transform);
            UIKit.Place(waitRoot, new Vector2(Size.x / 2, 124), new Vector2(Size.x, 96));
            var glassShadow = UIKit.Img("GlassShadow", waitRoot, SteamIcons.Get(Glyph.Hourglass), new Color(0, 0, 0, 0.7f));
            UIKit.Place(glassShadow.rectTransform, new Vector2(Size.x / 2 + 1.5f, 64 - 2.5f), new Vector2(46, 46));
            var glass = UIKit.Img("Glass", waitRoot, SteamIcons.Get(Glyph.Hourglass), SteamKit.Ink);
            UIKit.Place(glass.rectTransform, new Vector2(Size.x / 2, 64), new Vector2(46, 46));
            waitText = UIKit.Label("Seconds", waitRoot, "", 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(waitText.rectTransform, new Vector2(Size.x / 2, 20), new Vector2(Size.x, 34));
            UIKit.AddOutline(waitText, new Color(0, 0, 0, 0.95f), 2f);
            waitRoot.gameObject.SetActive(false);

            // 작은 압력계는 어두운 막 위에 (코스트가 모자란 카드의 붉은 칸이 막에 묻히지 않게)
            costCircle.SetAsLastSibling();

            back = UIKit.Img("Back", transform, UIKit.CardBack, Color.white);
            UIKit.Stretch(back.rectTransform);
            back.gameObject.SetActive(false);
        }

        static uint OwnerRgb(string id)
        {
            switch (id)
            {
                case CardLibrary.Nayu: return 0x6C5BD9;
                case CardLibrary.Rose: return 0xE0A030;
                case CardLibrary.Mari: return 0x8EE8C4; // 2026-11-30: 민트 (CharacterDef.Rgb와 같음)
                case CardLibrary.Cast: return 0xD8454A;
                case CardLibrary.Iso: return 0x4FB8C8;
                case CardLibrary.Beast: return 0xC46A3A;
                case CardLibrary.Cols: return 0xA6D93A;
                case CardLibrary.Luci: return 0xC850A0;
                case CardLibrary.Spil: return 0x5B86E5;
                default: return 0x777777;
            }
        }

        public static string OwnerName(string id)
        {
            switch (id)
            {
                case CardLibrary.Nayu: return "나유시우스";
                case CardLibrary.Rose: return "로제타";
                case CardLibrary.Mari: return "마리엔";
                case CardLibrary.Cast: return "카스틸";
                case CardLibrary.Iso: return "이소카";
                case CardLibrary.Beast: return "비스티";
                case CardLibrary.Cols: return "콜스틴";
                case CardLibrary.Luci: return "루시프";
                case CardLibrary.Spil: return "스필디";
                default: return "";
            }
        }

        static string OwnerInitial(string id)
        {
            var n = OwnerName(id);
            return string.IsNullOrEmpty(n) ? "?" : n.Substring(0, 1);
        }

        /// <summary>이 카드의 코스트가 원래보다 올랐는지(Up) · 싸졌는지(Down). 코스트 숫자 색 · 작은 압력계 · 큰 압력계(카드를 집었을 때)가 같이 씀</summary>
        public static GaugeTint CostTint(Battle b, CardInstance card)
        {
            float eff = b.PayCost(card);
            return eff > b.BaseCost(card.Def) ? GaugeTint.Up : eff < card.Def.Cost ? GaugeTint.Down : GaugeTint.None;
        }

        /// <summary>작은 압력계에 지금 전투 상태를 알림: 지금 코스트에서 이 카드가 쓸 양이 붉게, 모자라면 모든 칸이 붉게, 코스트 증감은 바늘 색 · 김</summary>
        void ApplyCostGauge(Battle b, float eff)
        {
            costGauge.Set(b.Cost, BattleConfig.CostSoftCap);
            costGauge.Preview(eff);
            costGauge.SetBlocked(eff > b.Cost + 0.0001f);
            var tint = CostTint(b, Card);
            costGauge.SetTint(tint);
            ShowCostDelta(tint);
        }

        /// <summary>코스트 증감 원판: 오름 = 빨간 바탕에 ▲, 내림 = 초록 바탕에 ▼, 그대로면 숨김</summary>
        void ShowCostDelta(GaugeTint tint)
        {
            if (costBadge == null) return;
            costBadge.gameObject.SetActive(tint != GaugeTint.None);
            if (tint == GaugeTint.None) return;
            bool up = tint == GaugeTint.Up;
            costBadge.color = up ? PressureGauge.NeedleUp : PressureGauge.NeedleDown;
            costArrow.color = up ? Color.white : SteamKit.OnBrass; // 밝은 초록 위에서는 어두운 화살표가 잘 보임
            costArrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, up ? 0f : 180f); // ↑ · ↓
            costArrow.rectTransform.anchoredPosition = new Vector2(BadgeSize / 2f, BadgeSize / 2f);
        }

        /// <summary>
        /// 전투 밖 (카드 소개창 · 도감, 2026-12-11 사용자 요청): 코스트가 가득 찬 압력계에서 이 카드가 쓰는 양을 붉게.
        /// 2026-12-18 사용자 요청: 전투 밖에서는 절대로 멈춰 있을 것 → 만들 때 바로 꽉 찬 모습을 그리고 압력계를 멈춤 (PressureGauge.Freeze)
        /// </summary>
        void ShowCostOnFullGauge()
        {
            costGauge.Freeze(BattleConfig.CostSoftCap, Card.Def.Cost);
            costGauge.SetRing(costRingColor);
            ShowCostDelta(GaugeTint.None);
        }

        // ───────── 상태 표시 ─────────
        public void Refresh(Battle b)
        {
            if (!faceUp) return;
            float eff = b.PayCost(Card); // 노랑 진공관의 할인이 있으면 소수
            // 원래 코스트(강화로 바뀌는 카드는 강화 후 값)보다 싸면 바늘이 초록, 비싸면 빨강 (CostTint. 2026-11-30: CPU 표적 +2 · 감전 +1 · 최종 보스 +2 등)
            ApplyCostGauge(b, eff);
            bool refund = b.RefundsOnPlay(Card);
            noCostBand.gameObject.SetActive(Card.Def.Cost > 0 && eff == 0 || refund);
            if (refund) noCostBand.GetComponentInChildren<Text>().text = "NO COST +1";
            else if (noCostBand.gameObject.activeSelf) noCostBand.GetComponentInChildren<Text>().text = "NO COST";

            bool epi = b.IsEpiphany(Card.Def);
            var divine = b.DivineOf(Card.Def);
            bool pendEpi = b.IsPendingEpiphany(Card.Def);
            bool pendDiv = b.IsPendingDivine(Card.Def);
            bool pendFlash = b.FlashRewardOf(Card.Def) != null;
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
            var flashCol = UIKit.Hex(0x7FE3F0);
            // 강화된 카스틸 카드: 금빛 대신 하얀 테두리가 숨 쉬듯 밝아졌다 어두워짐 (2026-11-29부터 속 불티 · 탄 궤적은 강화가 아니라 포신 예열 중인 피해 카드에 CastilFx가 그림)
            bool castEpi = epi && !pendEpi && Card.Def.Owner == CardLibrary.Cast;
            // 2026-11-30 사용자 요청: 카스틸 필살기는 처음부터 강화 카드와 같은 흰 테두리, 로제타 · 마리엔의 강화 카드와 필살기도 숨 쉬는 테두리
            // (카드 원화 위 입자는 RosettaFx · MarienFx가 그림)
            var accent = AccentOf(Card.Def, epi && !pendEpi);
            bool castLook = castEpi || accent == Accent.CastUlt;

            if (pendFlash) { epiText.text = "★ 발현"; epiText.color = Color.Lerp(flashCol, Color.white, pulse * 0.5f); }
            else if (pendDiv) { epiText.text = "★ 초강화"; epiText.color = Color.Lerp(UIKit.Hex(0xFF8CF0), Color.white, pulse * 0.5f); }
            else if (pendEpi) { epiText.text = "★ 강화"; epiText.color = Color.Lerp(UIKit.Hex(0xFFE08A), Color.white, pulse * 0.5f); }
            else
            {
                epiText.text = divine != DivineKind.None ? "초강화" : epi ? "강화" : "";
                epiText.color = divine != DivineKind.None ? UIKit.Hex(0xFF8CF0) : castEpi ? Color.white
                    : accent == Accent.RoseEpi ? RoseYellow : accent == Accent.MariEpi ? MariMint : UIKit.Hex(0xFFE08A);
            }

            float breath = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.5f);
            borderOutline.effectColor = pendFlash ? new Color(flashCol.r, flashCol.g, flashCol.b, pulse)
                : divine != DivineKind.None || pendDiv ? new Color(1f, 0.5f, 0.95f, pendDiv ? pulse : 0.6f)
                : castLook ? new Color(1f, 1f, 1f, breath)
                : accent != Accent.None ? AccentBorder(accent, breath)
                : epi || pendEpi ? new Color(1f, 0.85f, 0.3f, pendEpi ? pulse : 0.6f) : new Color(0, 0, 0, 0);

            // 이번 전투에 발현 · 강화가 대기 중인 카드는 반짝임
            if (State == Mode.Hand && (pendEpi || pendDiv || pendFlash))
            {
                var gc = pendFlash ? flashCol : pendDiv ? new Color(1f, 0.5f, 0.95f) : new Color(1f, 0.85f, 0.35f);
                glow.color = new Color(gc.r, gc.g, gc.b, 0.25f + 0.35f * pulse);
                pendingGlow = true;
            }
            else if (pendingGlow)
            {
                SetGlow(0f);
                pendingGlow = false;
            }

            // 로제타 · 마리엔 강조 카드는 카드 테두리와 색이 비슷해서 (노랑 · 보라 · 초록 카드) 바깥 빛도 같은 색으로 숨 쉼 (2026-11-30 화면 확인 후)
            bool accentGlow = !pendingGlow && divine == DivineKind.None && (State == Mode.Hand || State == Mode.Dragging)
                              && accent != Accent.None && accent != Accent.CastUlt;
            if (accentGlow)
            {
                var gc = AccentBorder(accent, breath);
                glow.color = new Color(gc.r, gc.g, gc.b, 0.2f + 0.5f * (breath - 0.5f) + (accent == Accent.RoseUlt || accent == Accent.MariUlt ? 0.1f : 0f));
                glow.rectTransform.sizeDelta = Size * 1.75f;
                accentGlowOn = true;
            }
            else if (accentGlowOn) ClearAccentGlow();

            bool inHand = Card.Zone == Zone.Hand;
            bool playable = inHand && b.CanPlay(Card);
            // 코스트만 모자란 카드 (2026-12-09): 모래시계 + 낼 수 있을 때까지 남은 초 = (필요 코스트 − 지금 코스트) ÷ 회복 속도.
            // 회복이 멈췄으면(코스트 한계) 초 대신 "정지". 그 밖의 이유(주인 전투 불능 · 동결 · 색 봉인 · 사용 조건)는 어두운 막만
            bool waiting = inHand && !playable && eff > b.Cost + 0.0001f && b.Result == BattleResult.None
                           && b.OwnerAlive(Card) && !b.OwnerHas(Card, Status.Freeze) && !(b.SealTimer > 0f && Card.Def.Color == b.SealedColor) && b.UseConditionMet(Card.Def);
            dim.gameObject.SetActive(inHand && !playable);
            dim.color = waiting ? DimWaiting : DimBlocked;
            float dimTarget = waiting && eff > 0 ? 1f - Mathf.Clamp01(b.Cost / eff) : 1f;
            // 코스트를 써서 막이 다시 덮일 때는 바로, 걷힐 때는 부드럽게 따라감 (자연 회복은 원래 연속이라 거의 그대로)
            dim.fillAmount = dimTarget >= dim.fillAmount ? dimTarget : Mathf.MoveTowards(dim.fillAmount, dimTarget, Time.unscaledDeltaTime * 1.5f);
            UpdateWaitHand(waiting ? 1f - dim.fillAmount : 0f);
            bool showWait = waiting && GameSettings.Current.cardWaitSeconds; // 설정 [카드 남은 시간] (2026-12-15)
            if (waitRoot.gameObject.activeSelf != showWait) waitRoot.gameObject.SetActive(showWait);
            if (waiting)
            {
                float rate = b.CostRegenRate;
                bool stalled = rate <= 0.0005f || b.Cost >= b.CostLimit - 0.0001f;
                float sec = stalled ? 0f : (eff - b.Cost) / rate;
                waitText.text = stalled ? "<size=20>정지</size>" : sec >= 99.5f ? "99초+" : sec >= 10f ? $"{sec:0}초" : $"{sec:0.0}초";
                waitText.color = stalled ? UIKit.Hex(0xFF9A50) : Color.white;
            }
            costGauge.SetRing(waiting ? SteamKit.Ink3 : costRingColor);
        }

        /// <summary>
        /// 코스트 대기 막의 바늘: 걷힌 비율 progress(0~1)만큼 위(12시)에서 시계 방향으로 돈 자리에, 카드 가운데부터 카드 가장자리까지.
        /// 막이 다 덮였거나 다 걷혔으면 숨김
        /// </summary>
        void UpdateWaitHand(float progress)
        {
            bool on = progress > 0.005f && progress < 0.995f;
            if (waitHand.gameObject.activeSelf != on) waitHand.gameObject.SetActive(on);
            if (!on) return;
            // Unity의 원형 채우기는 카드 칸을 정사각형으로 보고 각도를 나눔 → 같은 방식으로 정사각형 가장자리의 점을 구해 카드 크기로 늘림 (막의 경계와 바늘이 꼭 맞게)
            float ang = progress * Mathf.PI * 2f; // 시계 방향 각도 (0 = 위)
            float sx = Mathf.Sin(ang), sy = Mathf.Cos(ang);
            float edge = 1f / Mathf.Max(Mathf.Abs(sx), Mathf.Abs(sy));
            float hw = Size.x / 2f - 3f, hh = Size.y / 2f - 3f;
            Vector2 end = new Vector2(sx * edge * hw, sy * edge * hh);
            waitHand.rectTransform.sizeDelta = new Vector2(2.5f, end.magnitude);
            waitHand.rectTransform.localEulerAngles = new Vector3(0f, 0f, -Mathf.Atan2(end.x, end.y) * Mathf.Rad2Deg);
            waitHand.transform.SetSiblingIndex(dim.transform.GetSiblingIndex() + 1);
        }

        /// <summary>못 내는 카드를 덮는 막: 코스트 대기 (그을음 색, 채도 · 밝기를 낮춤) · 그 밖의 이유 (검정)</summary>
        static readonly Color DimWaiting = new Color(0.10f, 0.085f, 0.07f, 0.66f), DimBlocked = new Color(0, 0, 0, 0.55f);

        // ───────── 캐릭터별 강조 테두리 (2026-11-30) ─────────
        public enum Accent { None, CastUlt, RoseEpi, RoseUlt, MariEpi, MariUlt }

        /// <summary>로제타 강화 카드 강조색 (노랑)</summary>
        public static readonly Color RoseYellow = UIKit.Hex(0xFFD43B);
        /// <summary>로제타 필살기 강조색 (보라 · 빨강이 번갈아)</summary>
        public static readonly Color RoseViolet = UIKit.Hex(0xA45CFF), RoseRed = UIKit.Hex(0xFF3B4E);
        /// <summary>마리엔 테마 민트 (사용자 첨부 그림의 리본 · 완장 색)</summary>
        public static readonly Color MariMint = UIKit.Hex(0x8EE8C4);

        /// <summary>이 카드에 붙는 강조 (강화가 끝난 카드 · 필살기 카드). 대기 중인 강화(★ 강화)는 epi=false로 넘김</summary>
        public static Accent AccentOf(CardDef def, bool epi)
        {
            if (def == null || def.IsDerivative) return Accent.None;
            switch (def.Owner)
            {
                case CardLibrary.Cast: return def.IsLeaderCard ? Accent.CastUlt : Accent.None;
                case CardLibrary.Rose: return def.IsLeaderCard ? Accent.RoseUlt : epi ? Accent.RoseEpi : Accent.None;
                case CardLibrary.Mari: return def.IsLeaderCard ? Accent.MariUlt : epi ? Accent.MariEpi : Accent.None;
                default: return Accent.None;
            }
        }

        /// <summary>리더 스킬 버튼 둘레 강조 고리 색 (로제타 · 마리엔이 리더일 때, 손패 필살기 카드 테두리와 같은 색). 카스틸은 CastilFx가 그림</summary>
        public static Color? LeaderAccentColor(string leaderId)
        {
            float breath = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.5f);
            switch (leaderId)
            {
                case CardLibrary.Rose: return AccentBorder(Accent.RoseUlt, breath);
                case CardLibrary.Mari: return AccentBorder(Accent.MariUlt, breath);
                default: return null;
            }
        }

        /// <summary>강조 테두리 색: 카스틸 흰 테두리와 같은 박자(2.5)로 숨 쉼. 로제타 필살기는 보라 ↔ 빨강이 오감</summary>
        static Color AccentBorder(Accent a, float breath)
        {
            float t = Time.unscaledTime;
            switch (a)
            {
                case Accent.RoseEpi: return new Color(RoseYellow.r, RoseYellow.g, RoseYellow.b, breath);
                case Accent.RoseUlt:
                {
                    var c = Color.Lerp(RoseViolet, RoseRed, 0.5f + 0.5f * Mathf.Sin(t * 3.2f));
                    return new Color(c.r, c.g, c.b, 0.8f + 0.2f * Mathf.Sin(t * 6.4f));
                }
                case Accent.MariEpi:
                case Accent.MariUlt:
                {
                    var c = a == Accent.MariUlt ? Color.Lerp(MariMint, Color.white, 0.3f * (0.5f + 0.5f * Mathf.Sin(t * 5f))) : MariMint;
                    return new Color(c.r, c.g, c.b, breath);
                }
                default: return new Color(1f, 1f, 1f, breath);
            }
        }

        bool accentGlowOn;

        void ClearAccentGlow()
        {
            accentGlowOn = false;
            glow.color = new Color(glowBase.r, glowBase.g, glowBase.b, 0f);
            glow.rectTransform.sizeDelta = Size * 1.6f;
        }

        public void SetGlow(float a)
        {
            var c = glow.color;
            c.a = a;
            glow.color = c;
        }

        public void SetAlpha(float a) => group.alpha = a;

        /// <summary>카드 왼쪽 위 코스트 원의 자리 (카드 안 좌표, 좌하단 기준). 2026-12-09: 오른쪽 위 (134, 202) → 왼쪽 위</summary>
        public static readonly Vector2 CostLocalPos = new Vector2(28, 200);
        /// <summary>코스트 원(작은 압력계) 지름. 2026-12-11: 44 → 52 / 2026-12-13 사용자 요청: 예전 코스트 원만 한 크기로 (46), 숫자 없이 압력계만</summary>
        public const float CostSize = 46f;
        /// <summary>코스트 증감 원판 지름 (카드 안 단위. 터치 손패는 1.6배라 화면에서 약 35)</summary>
        const float BadgeSize = 25f;

        /// <summary>코스트 증감 원판의 화살 (위쪽): 가는 대 + 원판 폭 거의 전부를 쓰는 큰 삼각 머리</summary>
        static Sprite CostArrowSprite => SteamIcons.Custom("cost_delta_arrow", (x, y) =>
            Sd.U(Sd.Seg(x, y, 0f, -0.80f, 0f, 0.05f, 0.17f), Sd.Poly(x, y, CostArrowHead)));
        static readonly float[] CostArrowHead = { -0.80f, 0.02f, 0.80f, 0.02f, 0f, 0.90f };

        /// <summary>코스트 숫자가 바뀌었음을 보여 줌: 원이 톡 커졌다 돌아오고 색 고리가 퍼짐 (로제타 압력 조절 · 오버클럭)</summary>
        public void PulseCost(Color color, float delay = 0f)
        {
            if (isActiveAndEnabled) StartCoroutine(PulseCostRoutine(color, delay));
        }

        IEnumerator PulseCostRoutine(Color color, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            var ring = UIKit.Img("CostPulse", face.transform, UIKit.Ring, color);
            UIKit.Place(ring.rectTransform, CostLocalPos, new Vector2(42, 42));
            const float dur = 0.5f;
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                float s = 1f + 0.55f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.6f));
                costCircle.localScale = new Vector3(s, s, 1f);
                float r = Mathf.Lerp(1f, 2.6f, UIKit.EaseOutCubic(k));
                ring.rectTransform.localScale = new Vector3(r, r, 1f);
                ring.color = new Color(color.r, color.g, color.b, 1f - k);
                yield return null;
            }
            costCircle.localScale = Vector3.one;
            Destroy(ring.gameObject);
        }

        public void SetRaycast(bool on)
        {
            group.blocksRaycasts = on;
            group.interactable = on;
        }

        public void ShowFace(bool up, bool animate)
        {
            if (!animate)
            {
                faceUp = up;
                face.SetActive(up);
                back.gameObject.SetActive(!up);
                flip = 1f;
                return;
            }
            if (faceUp == up) return;
            StartCoroutine(FlipRoutine(up));
        }

        IEnumerator FlipRoutine(bool up)
        {
            const float half = 0.09f;
            for (float t = 0; t < half; t += Time.unscaledDeltaTime) { flip = 1f - t / half; yield return null; }
            faceUp = up;
            face.SetActive(up);
            back.gameObject.SetActive(!up);
            for (float t = 0; t < half; t += Time.unscaledDeltaTime) { flip = t / half; yield return null; }
            flip = 1f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // 카스틸 포신 예열 맥동: 손에 있을 때만, 강화 대기 반짝임이 없을 때만. 손을 떠나면 바깥 빛을 원래 카드 색으로 돌려놓음
            if (State == Mode.Hand && !pendingGlow && HeatGlow.a > 0.001f)
            {
                glow.color = HeatGlow;
                glow.rectTransform.sizeDelta = Size * HeatGlowScale;
                heatOn = true;
            }
            else if (heatOn)
            {
                heatOn = false;
                glow.color = new Color(glowBase.r, glowBase.g, glowBase.b, 0f);
                glow.rectTransform.sizeDelta = Size * 1.6f;
            }
            if (accentGlowOn && State != Mode.Hand && State != Mode.Dragging) ClearAccentGlow(); // 손을 떠나면 강조 빛도 끔
            if (State == Mode.Hidden)
            {
                group.alpha = 0f;
                Delay -= dt;
                if (Delay <= 0f)
                {
                    State = Mode.Hand;
                    group.alpha = 1f;
                    StartCoroutine(DelayedFlipUp());
                }
            }
            if (State == Mode.Hand || State == Mode.Dragging)
            {
                float k = 1f - Mathf.Exp(-(State == Mode.Dragging ? 30f : 13f) * dt);
                rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, TargetPos, k);
                float s = Mathf.Lerp(rt.localScale.y, TargetScale, k);
                rt.localScale = new Vector3(s * flip, s, 1f);
                float rot = Mathf.LerpAngle(rt.localEulerAngles.z, TargetRot, k);
                rt.localEulerAngles = new Vector3(0, 0, rot);
            }
            else if (State == Mode.Flying)
            {
                rt.localScale = new Vector3(FlyScale * flip, FlyScale, 1f);
            }
        }

        IEnumerator DelayedFlipUp()
        {
            yield return new WaitForSecondsRealtime(0.08f);
            ShowFace(true, true);
        }

        // ───────── 입력 ─────────
        public void OnPointerEnter(PointerEventData e) { if (State == Mode.Hand) owner.SetHovered(this); }
        public void OnPointerExit(PointerEventData e) { owner.ClearHovered(this); }

        // 누르고 있는 시간 (2026-12-07 모바일): 터치는 길게 누르면 카드 정보만 보고 내지 않음 (BattleView.OnCardClicked)
        float pressAt;
        bool pressing, lastLong;

        /// <summary>지금 길게 누르고 있음 (터치에서 카드 정보를 띄우는 조건)</summary>
        public bool LongHeld => pressing && Time.unscaledTime - pressAt >= MobileUI.LongPress;

        public void OnPointerDown(PointerEventData e)
        {
            pressing = true;
            pressAt = Time.unscaledTime;
        }

        public void OnPointerUp(PointerEventData e)
        {
            lastLong = pressing && Time.unscaledTime - pressAt >= MobileUI.LongPress;
            pressing = false;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (dragged || State != Mode.Hand) return;
            if (e.button == PointerEventData.InputButton.Right) return;
            owner.OnCardClicked(this, lastLong);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (State != Mode.Hand || e.button != PointerEventData.InputButton.Left) return;
            dragged = true;
            State = Mode.Dragging;
            owner.OnCardDragBegin(this);
        }

        public void OnDrag(PointerEventData e)
        {
            if (State != Mode.Dragging) return;
            owner.OnCardDrag(this, e.position);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (State != Mode.Dragging) { dragged = false; return; }
            State = Mode.Hand;
            owner.OnCardDragEnd(this, e.position);
            StartCoroutine(ClearDragFlag());
        }

        IEnumerator ClearDragFlag()
        {
            yield return null;
            dragged = false;
        }
    }
}
