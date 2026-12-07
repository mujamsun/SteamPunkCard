using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SteamPunkCard.Battle.View
{
    /// <summary>
    /// 피해 · 회복 · 보호막을 이펙트가 닿는 순간에 보여 줌 (2026-11-28).
    /// 전투 계산은 카드를 낸 순간 그대로 끝나고, 화면(체력바 · 보호막 · 숫자 · 맞는 동작 · 쓰러짐)만 늦춤.
    ///   카드 사용 · 리더 스킬 · 구급 캡슐 · 콜스틴 방전 / 색 효과가 시작될 때 타격 묶음(Hit)을 엶. 그 효과 안에서 생긴 변화는 묶음에 쌓임
    ///   캐릭터 이펙트(CastilFx 등)가 Claim으로 묶음을 받아 두었다가 탄이 맞는 순간 · 막이 펼쳐지는 순간 · 캡슐이 터지는 순간에 Release
    ///   이펙트가 받지 않은 묶음은 카드가 가운데에서 터지는 순간(CardDelay)에 풀리고 (캡슐 · 방전은 바로), 받았더라도 MaxWait이 지나면 강제로 풀림
    ///   적의 공격 · 지속 회복처럼 묶음 밖에서 생긴 변화는 바로 보임
    /// </summary>
    public class ImpactGate : MonoBehaviour
    {
        /// <summary>BattleView.PlayRoutine에서 카드가 가운데에 닿아 터지는 순간</summary>
        public const float CardDelay = 0.16f;
        const float MaxWait = 2.5f;

        public sealed class Hit
        {
            internal ImpactGate gate;
            internal int scope;
            internal float defaultAt, deadline;
            internal bool claimed, done;
            internal readonly List<Entry> entries = new List<Entry>();

            /// <summary>그 유닛에게 쌓인 변화만 보여 줌 (여러 명에게 차례로 닿는 이펙트)</summary>
            public void Release(Unit u) { if (gate != null && !done) gate.ReleaseUnit(this, u); }
            public void Release(UnitView v) { if (v != null) Release(v.Unit); }
            /// <summary>남은 변화를 전부 보여 주고 묶음을 닫음</summary>
            public void ReleaseAll() { if (gate != null && !done) gate.ReleaseAllOf(this); }
        }

        internal sealed class Entry
        {
            public Unit U;
            public int Hp, Shield;
            public bool Died;
            public Action Show;
        }

        sealed class Pending { public int Hp, Shield, Deaths; }

        Battle b;
        readonly List<Hit> open = new List<Hit>();   // 지금 처리 중인 효과의 묶음 (안쪽 효과가 뒤)
        readonly List<Hit> live = new List<Hit>();   // 아직 다 풀리지 않은 묶음
        readonly Dictionary<Unit, Pending> pending = new Dictionary<Unit, Pending>();
        readonly Dictionary<Unit, (int hp, int shield)> last = new Dictionary<Unit, (int, int)>();

        static float Now => Time.unscaledTime;

        /// <summary>캐릭터 이펙트보다 먼저 만들어야 함 (같은 이벤트에서 묶음을 먼저 열어야 이펙트가 Claim으로 받을 수 있음)</summary>
        public static ImpactGate Create(Transform parent, Battle battle)
        {
            var go = new GameObject("ImpactGate");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<ImpactGate>();
            g.b = battle;
            // 카드 · 리더 스킬 · 캡슐은 효과가 시작되기 바로 전에 불림 → 다음 효과 번호. 방전 · 색 효과는 방전 효과 안에서 불림 → 지금 번호
            battle.CardPlayed += (c, exhaust) => g.Open(battle.NextScopeId, CardDelay);
            battle.LeaderSkillUsed += ch => g.Open(battle.NextScopeId, CardDelay);
            battle.CardBurst += c => g.Open(battle.NextScopeId, 0f);
            battle.DischargeZapped += e => g.Open(battle.ScopeId, 0f);
            battle.CircuitTriggered += (c, paid, t) => g.Open(battle.ScopeId, 0f);
            g.Sync();
            return g;
        }

        void Open(int scope, float defaultDelay)
        {
            Prune();
            var h = new Hit { gate = this, scope = scope, defaultAt = Now + defaultDelay, deadline = Now + MaxWait };
            open.Add(h);
            live.Add(h);
        }

        /// <summary>끝난 효과의 묶음을 위에서부터 걷어냄 (아직 시작 전인 묶음은 남김)</summary>
        void Prune()
        {
            while (open.Count > 0)
            {
                var top = open[open.Count - 1];
                if (top.scope >= b.NextScopeId || b.ScopeOpen(top.scope)) break;
                open.RemoveAt(open.Count - 1);
            }
        }

        Hit Current
        {
            get
            {
                Prune();
                return open.Count > 0 ? open[open.Count - 1] : null;
            }
        }

        /// <summary>
        /// 지금 열린 묶음을 이펙트가 맡음 (CardPlayed · CardBurst · DischargeZapped · CircuitTriggered를 처리하는 중에 부름).
        /// 맡았으면 반드시 Release / ReleaseAll을 불러야 함 (안 부르면 MaxWait 뒤에 풀림). 열린 묶음이 없으면 null
        /// </summary>
        public Hit Claim()
        {
            var h = Current;
            if (h != null) h.claimed = true;
            return h;
        }

        /// <summary>
        /// 유닛 하나의 변화를 보여 주는 일. 묶음이 열려 있으면 묶음이 풀릴 때까지 미루고, 그동안 체력바 · 보호막은 변하기 전 값으로 보임.
        /// 같은 변화에 여러 번 불러도 됨 (체력 차이는 처음 부른 쪽에 붙음)
        /// </summary>
        public void Defer(Unit u, Action show, bool died = false)
        {
            if (u == null) { show?.Invoke(); return; }
            var (h0, s0) = last.TryGetValue(u, out var l) ? l : (u.Hp, u.Shield);
            int dh = u.Hp - h0, ds = u.Shield - s0;
            last[u] = (u.Hp, u.Shield);
            var hit = Current;
            // 설정 [피해 표시 시점: 바로] (2026-12-01): 묶음에 쌓지 않고 카드를 낸 순간 그대로 보여 줌
            if (hit == null || hit.done || !GameSettings.Current.impactSync) { show?.Invoke(); return; }
            hit.entries.Add(new Entry { U = u, Hp = dh, Shield = ds, Died = died, Show = show });
            if (!pending.TryGetValue(u, out var p)) pending[u] = p = new Pending();
            p.Hp += dh;
            p.Shield += ds;
            if (died) p.Deaths++;
        }

        void ReleaseUnit(Hit h, Unit u)
        {
            for (int i = 0; i < h.entries.Count; i++)
            {
                if (h.entries[i].U != u) continue;
                var e = h.entries[i];
                h.entries.RemoveAt(i--);
                Show(e);
            }
        }

        void ReleaseAllOf(Hit h)
        {
            h.done = true;
            live.Remove(h);
            var list = h.entries.ToArray();
            h.entries.Clear();
            foreach (var e in list) Show(e);
        }

        void Show(Entry e)
        {
            if (pending.TryGetValue(e.U, out var p))
            {
                p.Hp -= e.Hp;
                p.Shield -= e.Shield;
                if (e.Died) p.Deaths--;
                if (p.Hp == 0 && p.Shield == 0 && p.Deaths <= 0) pending.Remove(e.U);
            }
            try { e.Show?.Invoke(); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        /// <summary>delay초 뒤에 그 유닛 몫을 풀어 줌 (이펙트가 아군마다 시간차로 닿을 때)</summary>
        public static IEnumerator ReleaseAfter(Hit hit, Unit u, float delay)
        {
            if (hit == null) yield break;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            hit.Release(u);
        }

        public static IEnumerator ReleaseAllAfter(Hit hit, float delay)
        {
            if (hit == null) yield break;
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            hit.ReleaseAll();
        }

        // ───────── 화면에 보이는 값 ─────────
        public int ShownHp(Unit u) => u != null && pending.TryGetValue(u, out var p) ? Mathf.Clamp(u.Hp - p.Hp, 0, u.MaxHp) : u?.Hp ?? 0;
        public int ShownShield(Unit u) => u != null && pending.TryGetValue(u, out var p) ? Mathf.Max(0, u.Shield - p.Shield) : u?.Shield ?? 0;
        /// <summary>쓰러졌어도 쓰러뜨린 이펙트가 아직 닿지 않았으면 살아 있는 것처럼 보임</summary>
        public bool ShownAlive(Unit u) => u != null && (u.Alive || (pending.TryGetValue(u, out var p) && p.Deaths > 0));

        void LateUpdate()
        {
            if (b == null) return;
            open.Clear(); // 효과 처리는 한 프레임 안에서 끝남
            float now = Now;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                if (i >= live.Count) continue;
                var h = live[i];
                if (h.done) { live.RemoveAt(i); continue; }
                if (now >= h.deadline || (!h.claimed && now >= h.defaultAt)) ReleaseAllOf(h);
            }
            Sync();
        }

        /// <summary>프레임 끝의 체력 · 보호막을 기억 (다음 변화의 차이를 잴 기준)</summary>
        void Sync()
        {
            last.Clear();
            foreach (var u in b.Allies) last[u] = (u.Hp, u.Shield);
            foreach (var u in b.Enemies) last[u] = (u.Hp, u.Shield);
        }
    }
}
