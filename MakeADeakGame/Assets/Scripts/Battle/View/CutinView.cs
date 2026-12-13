using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 카드를 집으면 왼쪽 화면을 가리는 큰 그림 (2026-11-23, Docs/Art/캐릭터_아트_가이드.md 2번).
    /// 손패 카드에 마우스만 올려도 대기 그림이 들어옴 (뒤는 덜 어둡게), 마우스가 벗어나면 빠짐.
    /// 집는 순간 왼쪽에서 미끄러져 들어오고 뒤가 어두워짐 → 들고 있는 동안 숨쉬듯 움직임 →
    /// 카드를 내면 시전 포즈로 0.25초 바뀐 뒤 왼쪽으로 빠지며 사라짐 (안 내고 놓으면 바로 빠짐).
    /// 그림은 1920×1080 화면 크기 그대로라 위치 계산 없이 화면 전체에 깔면 됨. 그림이 없는 캐릭터는 아무것도 안 함.
    /// 필살기 카드 · 리더 전투원의 카드 · 리더 스킬에서만 부름 (BattleView.ShowsCutin). 2026-12-01부터 어느 카드에서 나올지는 설정(GameSettings: 리더 / 일반 전투원별 모든 카드 · 필살기만 · 끔)이 정함. 2026-11-28부터 SD 시전 동작은 컷인과 따로 모든 카드에서 나옴
    /// 2026-11-29: 대기 그림이 없고 시전 그림만 있으면 대기에도 시전 그림을 씀 (카스틸은 컷인 대기를 만들지 않기로 함, 11-29 사용자 결정).
    /// 카스틸은 시전 포즈에서 앞으로 나가는 대신 총구 섬광 + 반동으로 뒤로 순간 밀려남 (RecoilBody)
    /// </summary>
    public class CutinView : MonoBehaviour
    {
        const float InTime = 0.15f, CastTime = 0.25f, OutTime = 0.28f;
        const float DimAlpha = 0.45f, HoverDimAlpha = 0.25f, SlideIn = 260f, SlideOut = 340f;

        // 카스틸 반동 (2026-11-29). 좌표는 cutin_cast.png(1920×1080) 안, 좌하단 기준
        static readonly Vector2 CastilMuzzle = new Vector2(1506f, 590f);   // 총구 끝
        static readonly Vector2 CastilShoulder = new Vector2(80f, 450f);   // 개머리판이 닿는 어깨 (반동으로 들릴 때 회전 중심)
        const float RecoilTime = 0.34f;

        Image dim, pic, recoilFlash;
        RectTransform picRt;
        float baseX;
        string charId;
        Coroutine running;
        bool holding;
        bool casting;      // 시전 포즈 → 퇴장 중
        float holdStart;

        public static CutinView Create(Transform layer)
        {
            var root = UIKit.Rect("Cutin", layer);
            UIKit.Stretch(root);
            var v = root.gameObject.AddComponent<CutinView>();
            v.dim = UIKit.Img("Dim", root, null, new Color(0, 0, 0, 0));
            UIKit.Stretch(v.dim.rectTransform); MobileUI.Bleed(v.dim); // 넓은 화면: 무대 밖 좌우까지 덮음
            v.pic = UIKit.Img("Pic", root, null, new Color(1, 1, 1, 0));
            v.picRt = v.pic.rectTransform;
            // 터치 · 넓은 화면: 그림의 왼쪽 끝을 무대가 아니라 화면 왼쪽 끝에 맞춤 (안 그러면 그림이 잘린 세로선이 화면 안에 보임, 2026-12-13)
            v.baseX = MobileUI.Active ? 960f - MobileUI.CanvasHalfW : 0f;
            UIKit.Place(v.picRt, new Vector2(v.baseX, 0f), new Vector2(1920, 1080), Vector2.zero);
            v.pic.enabled = false;
            return v;
        }

        /// <summary>카드를 집음 (마우스만 올렸을 때는 뒤를 덜 어둡게)</summary>
        public void Show(string owner, float dimAlpha = DimAlpha)
        {
            var sprite = IdleSprite(owner);
            if (sprite == null)
            {
                // 그림 없는 캐릭터 카드: 떠 있던 컷인은 자연스럽게 빠짐
                if (holding) { holding = false; Run(ExitRoutine()); }
                return;
            }
            bool same = holding && charId == owner && pic.enabled;
            casting = false; // 끌어서 집으면 시전 중이던 컷인도 바로 새 카드로 (StopCoroutine은 finally를 안 부름)
            charId = owner;
            pic.sprite = sprite;
            pic.enabled = true;
            holding = true;
            if (!same) holdStart = Time.unscaledTime;
            Run(EnterRoutine(dimAlpha));
        }

        /// <summary>손패 카드에 마우스를 올림 (2026-11-23): 집기 전에도 컷인 대기 그림이 들어옴. 매 프레임 불러도 됨</summary>
        public void Hover(string owner)
        {
            if (casting) return; // 방금 낸 카드의 시전 포즈 · 퇴장은 끝까지 보여 줌 (다음 카드가 마우스 밑으로 밀려와도)
            if (holding && charId == owner && pic.enabled) return;
            if (!holding && IdleSprite(owner) == null) return;
            Show(owner, HoverDimAlpha);
        }

        /// <summary>마우스가 카드에서 벗어남. 시전 포즈 중(냈을 때)이면 건드리지 않음</summary>
        public void Unhover()
        {
            if (holding) Release(false);
        }

        /// <summary>이 캐릭터의 대기 컷인이 떠 있는지 (마우스를 올려 둔 채 클릭으로 냈을 때 Flash 대신 바로 시전 포즈로)</summary>
        public bool IsHolding(string owner) => holding && pic.enabled && charId == owner;

        /// <summary>집었던 카드를 놓음. played = 실제로 냈는지</summary>
        public void Release(bool played)
        {
            if (!pic.enabled || !holding) return;
            holding = false;
            Run(played ? CastThenExit() : ExitRoutine());
        }

        /// <summary>집지 않고 바로 낸 카드 (클릭): 짧게 들어왔다가 시전 포즈 후 빠짐</summary>
        public void Flash(string owner)
        {
            var sprite = IdleSprite(owner);
            if (sprite == null) return;
            charId = owner;
            pic.sprite = sprite;
            pic.enabled = true;
            holding = false;
            Run(FlashRoutine());
        }

        public void Hide()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            KillRecoilFlash();
            holding = false;
            casting = false;
            pic.enabled = false;
            dim.color = new Color(0, 0, 0, 0);
        }

        void Run(IEnumerator r)
        {
            if (running != null) StopCoroutine(running);
            KillRecoilFlash(); // StopCoroutine은 finally를 안 부르니 반동 중 끊겨도 섬광이 남지 않게
            running = StartCoroutine(r);
        }

        /// <summary>컷인 대기 그림. 없으면 시전 그림으로 대신 (2026-11-29, 카스틸은 컷인 대기 없이 시전 그림 하나만 씀)</summary>
        static Sprite IdleSprite(string owner) => CharacterArt.Cutin(owner, false) ?? CharacterArt.Cutin(owner, true);

        void Set(float x, float alpha, float scale)
        {
            picRt.anchoredPosition = new Vector2(baseX + x, 0);
            picRt.localScale = new Vector3(scale, scale, 1f);
            picRt.localEulerAngles = Vector3.zero; // 반동으로 돌아간 각도를 되돌림
            pic.color = new Color(1, 1, 1, alpha);
        }

        void KillRecoilFlash()
        {
            if (recoilFlash != null) Destroy(recoilFlash.gameObject);
            recoilFlash = null;
        }

        IEnumerator EnterRoutine(float dimAlpha)
        {
            dimAlpha *= GameSettings.CutinDimScale; // 설정: 컷인 뒤 어둡게 (2026-12-01)
            float x0 = pic.color.a > 0.01f ? picRt.anchoredPosition.x - baseX : -SlideIn;
            float d0 = dim.color.a;
            for (float t = 0; t < InTime; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseOutCubic(t / InTime);
                Set(Mathf.Lerp(x0, 0, k), Mathf.Max(pic.color.a, k), 1f);
                dim.color = new Color(0, 0, 0, Mathf.Lerp(d0, dimAlpha, k));
                yield return null;
            }
            Set(0, 1, 1);
            dim.color = new Color(0, 0, 0, dimAlpha);
            running = null;
        }

        IEnumerator CastThenExit()
        {
            casting = true;
            try { yield return CastBody(); }
            finally { casting = false; }
        }

        IEnumerator CastBody()
        {
            var cast = CharacterArt.Cutin(charId, true);
            if (cast != null) pic.sprite = cast;
            if (charId == CardLibrary.Cast && cast != null) { yield return RecoilBody(); yield break; }
            for (float t = 0; t < CastTime; t += Time.unscaledDeltaTime)
            {
                float k = t / CastTime;
                Set(Mathf.Lerp(0, 24f, UIKit.EaseOutCubic(Mathf.Min(1, k * 2))), 1f, Mathf.Lerp(1.04f, 1f, k));
                yield return null;
            }
            yield return ExitRoutine();
        }

        /// <summary>
        /// 카스틸 시전 (2026-11-29): 쏘는 순간 총구에 섬광이 터지고, 반동으로 0.04초 만에 뒤(왼쪽)로 확 밀리며
        /// 어깨를 중심으로 총구가 살짝 들림 → 남은 시간 동안 조금 덜 밀린 자리로 돌아온 뒤 평소처럼 왼쪽으로 빠짐
        /// </summary>
        IEnumerator RecoilBody()
        {
            var fs = CharacterArt.Fx(CardLibrary.Cast, "muzzle_flash");
            if (fs != null)
            {
                recoilFlash = UIKit.Img("MuzzleFlash", picRt, fs, Color.clear);
                recoilFlash.raycastTarget = false;
                recoilFlash.preserveAspect = true;
                UIKit.Place(recoilFlash.rectTransform, CastilMuzzle + new Vector2(70f, 0f), new Vector2(320f, 320f));
            }
            const float Kick = 0.04f;
            for (float t = 0; t < RecoilTime; t += Time.unscaledDeltaTime)
            {
                float kick = t < Kick ? UIKit.EaseOutCubic(t / Kick) : Mathf.Lerp(1f, 0.3f, UIKit.EaseOutCubic((t - Kick) / (RecoilTime - Kick)));
                // 아래로 12px: 어깨 기준으로 돌면 그림 아래 끝(잘린 몸통)이 들려서 화면 아래에 틈이 생기지 않게
                RecoilPose(new Vector2(-60f * kick, -12f * kick), 3f * kick, 1f + 0.025f * kick);
                if (recoilFlash != null)
                {
                    float fk = Mathf.Clamp01(t / 0.13f);
                    var col = Color.Lerp(new Color(1f, 0.97f, 0.88f), new Color(1f, 0.55f, 0.32f), fk); // 백열 → 주황
                    recoilFlash.color = new Color(col.r, col.g, col.b, 1f - fk);
                    float s = Mathf.Lerp(0.6f, 1.3f, UIKit.EaseOutCubic(fk));
                    recoilFlash.rectTransform.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }
            KillRecoilFlash();
            yield return ExitRoutine();
        }

        /// <summary>어깨(CastilShoulder)를 중심으로 angle만큼 돌리고 scale을 준 뒤 offset만큼 옮긴 자세 (pic의 pivot은 좌하단)</summary>
        void RecoilPose(Vector2 offset, float angle, float scale)
        {
            var rot = Quaternion.Euler(0f, 0f, angle);
            Vector2 turned = rot * (Vector3)(CastilShoulder * scale);
            picRt.anchoredPosition = new Vector2(baseX, 0f) + offset + CastilShoulder - turned;
            picRt.localEulerAngles = new Vector3(0f, 0f, angle);
            picRt.localScale = new Vector3(scale, scale, 1f);
            pic.color = Color.white;
        }

        IEnumerator FlashRoutine()
        {
            for (float t = 0; t < 0.1f; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseOutCubic(t / 0.1f);
                Set(Mathf.Lerp(-SlideIn, 0, k), k, 1f);
                dim.color = new Color(0, 0, 0, DimAlpha * 0.6f * k * GameSettings.CutinDimScale);
                yield return null;
            }
            yield return CastThenExit();
        }

        IEnumerator ExitRoutine()
        {
            float x0 = picRt.anchoredPosition.x - baseX, a0 = pic.color.a, d0 = dim.color.a, s0 = picRt.localScale.x;
            for (float t = 0; t < OutTime; t += Time.unscaledDeltaTime)
            {
                float k = UIKit.EaseInCubic(t / OutTime);
                Set(Mathf.Lerp(x0, -SlideOut, k), a0 * (1f - k), s0);
                dim.color = new Color(0, 0, 0, d0 * (1f - k));
                yield return null;
            }
            pic.enabled = false;
            dim.color = new Color(0, 0, 0, 0);
            running = null;
        }

        void Update()
        {
            // 들고 있는 동안: 숨쉬기 (아주 살짝 위아래 + 크기)
            if (!holding || running != null || !pic.enabled) return;
            float t = Time.unscaledTime - holdStart;
            picRt.anchoredPosition = new Vector2(baseX, Mathf.Sin(t * 2.4f) * 4f);
            float s = 1f + Mathf.Sin(t * 2.4f + 0.6f) * 0.006f;
            picRt.localScale = new Vector3(s, s, 1f);
        }
    }
}
