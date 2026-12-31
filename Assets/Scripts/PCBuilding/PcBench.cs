using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RigRepair
{
    public enum Tool { Hand, Screwdriver, Brush, Air, Cloth, Paste, Tester }

    /// <summary>
    /// Tamir ve toplama tezgâhının girdisi: seçili alete göre vida, kablo, parça, toz ve macun işlemleri.
    /// Kuralları PcState'e sorar, sonucu PcRigView'a gösterir.
    /// </summary>
    public class PcBench : MonoBehaviour
    {
        public PcState State { get; private set; }
        public PcRigView View { get; private set; }
        public Tool Tool { get; private set; }
        public Action Changed; public Action<string, bool> Message;
        public string HoverText { get; private set; }
        public bool Busy { get; private set; }
        public bool Powered { get; private set; }
        GameDatabase db; StationRoot st; RigTarget hover; SlotState held; GameObject heldGo; Slot? heldFrom; readonly List<GameObject> ghosts = new(); ParticleSystem puff; float loop; Slot? aim;

        public static PcBench Create(StationRoot root, PcState s)
        {
            var g = new GameObject("tezgah"); g.transform.SetParent(root.anchor, false); var b = g.AddComponent<PcBench>(); b.st = root; b.State = s; b.db = Game.Db; b.View = g.AddComponent<PcRigView>(); b.View.Build(s, b.db, Game.Art); b.MakePuff(); return b;
        }
        public static string ToolName(Tool t) => t switch { Tool.Hand => Loc.T("El"), Tool.Screwdriver => Loc.T("Tornavida"), Tool.Brush => Loc.T("Fırça"), Tool.Air => Loc.T("Hava üfleyici"), Tool.Cloth => Loc.T("Temizlik bezi"), Tool.Paste => Loc.T("Termal macun"), _ => Loc.T("Test cihazı") };
        public static string ToolHint(Tool t) => t switch { Tool.Hand => Loc.T("Kapağı ve kabloları tıkla, parçaları sürükle."), Tool.Screwdriver => Loc.T("Vidalara tıkla: sök ya da tak."), Tool.Brush => Loc.T("Basılı tutup tozlu yüzeylerde gezdir. Anakart ve kartta etkili."), Tool.Air => Loc.T("Basılı tut. Fan ve soğutucuda etkili."), Tool.Cloth => Loc.T("İşlemcideki eski macunu ovala."), Tool.Paste => Loc.T("İşlemci üzerinde basılı tut, doğru miktarda bırak."), _ => Loc.T("Bir parçaya tıklayıp ölç.") };
        public void SetTool(Tool t) { Tool = t; GameEvents.Play("tik"); Changed?.Invoke(); }
        void Say(string m, bool bad = false) { Message?.Invoke(m, bad); if (bad) GameEvents.Play("hata"); }
        void Mistake(string m) { if (!Game.Upgrades.Has(EquipmentEffect.AntiStatic)) State.mistakes++; Say(m, true); }
        public bool Fast => Game.Upgrades.Has(EquipmentEffect.FastScrews);

        void Update()
        {
            if (Busy || Game.UI.Modal) { Hover(null); return; } bool ui = Game.UI.PointerOverUI; var ray = st.cam.ScreenPointToRay(GameInput.Pointer);
            if (held != null) { DragHeld(ray); return; }
            RigTarget t = ui ? null : PickAt(ray); Hover(t);
            if (!ui && Tool is Tool.Brush or Tool.Air && !ui) { if (GameInput.ClickHeld) Clean(ray); return; }
            if (Tool is Tool.Cloth or Tool.Paste) { if (!ui && GameInput.ClickHeld) PasteWork(t); if (GameInput.ClickUp) Changed?.Invoke(); return; }
            if (!ui && t && GameInput.ClickDown) Use(t);
        }
        /// <summary>İmlecin altındaki, seçili alete uygun hedef.</summary>
        public RigTarget PickAt(Ray ray) => Physics.Raycast(ray, out var hit, 100, 1 << Layers.Bench, QueryTriggerInteraction.Collide) ? Prefer(ray, OnBoard(ray, hit.collider.GetComponent<RigTarget>())) : null;
        /// <summary>Anakartın kutusu üzerindeki işlemci, RAM ve SSD'yi örter; ışın onlardan birine de değiyorsa o seçilir.</summary>
        RigTarget OnBoard(Ray ray, RigTarget t)
        {
            if (!t || t.kind != RigKind.Part || t.slot != Slot.Motherboard) return t; float best = float.MaxValue; var r = t; foreach (var h in Physics.RaycastAll(ray, 100, 1 << Layers.Bench)) { var o = h.collider.GetComponent<RigTarget>(); if (o && o != t && o.kind is RigKind.Part or RigKind.Cpu && o.slot != Slot.Motherboard && h.distance < best && PcState.OnMotherboard(o.slot)) { best = h.distance; r = o; } } return r;
        }
        /// <summary>Küçük vida ve fişler, önlerindeki büyük parçadan önce seçilir.</summary>
        RigTarget Prefer(Ray ray, RigTarget first)
        {
            RigTarget best = first; float bd = float.MaxValue; foreach (var h in Physics.SphereCastAll(ray, .06f, 100, 1 << Layers.Bench)) { var r = h.collider.GetComponent<RigTarget>(); if (!r) continue; bool want = Tool == Tool.Screwdriver ? r.kind is RigKind.Screw or RigKind.PanelScrew : Tool == Tool.Hand ? r.kind is RigKind.Cable : Tool is Tool.Cloth or Tool.Paste ? r.kind == RigKind.Cpu : false; if (want && (State.panelOn ? r.kind == RigKind.PanelScrew || Tool != Tool.Screwdriver && !State.panelOn : true) && h.distance < bd) { bd = h.distance; best = r; } } return best;
        }

        void Hover(RigTarget t)
        {
            if (hover == t) return; if (hover) View.Highlight(hover, false); hover = t; HoverText = null; if (!t) return; View.Highlight(t, true);
            HoverText = t.kind switch { RigKind.Panel => State.panelOn ? Loc.T("Yan kapak") : Loc.T("Yan kapağı tak"), RigKind.PanelScrew => Loc.T("Kapak vidası"), RigKind.Screw => Loc.F($"{PcState.SlotName(t.slot)} vidası"), RigKind.Cable => State[t.slot].cable ? Loc.F($"{PcState.SlotName(t.slot)} kablosu (bağlı)") : Loc.F($"{PcState.SlotName(t.slot)} kablosu (boşta)"), RigKind.Tray => t.index < State.tray.Count ? db.Product(State.tray[t.index].part)?.Title : null, _ => $"{PcState.SlotName(t.slot)}: {db.Product(State[t.slot].part)?.Title}" };
        }

        // ---------------- Tıklama ----------------
        void Use(RigTarget t)
        {
            if (Powered) { Say(Loc.T("Önce bilgisayarı kapat."), true); return; }
            if (Tool == Tool.Tester) { Measure(t); return; }
            if (Tool == Tool.Screwdriver)
            {
                if (t.kind == RigKind.PanelScrew) StartCoroutine(ScrewPanel(t)); else if (t.kind == RigKind.Screw) { if (State.CanScrew(t.slot, db) is { } w) Say(w, true); else StartCoroutine(ScrewPart(t)); } else Say(Loc.T("Tornavida yalnızca vidalarda işe yarar."), true); return;
            }
            switch (t.kind)
            {
                case RigKind.Panel: if (State.panelOn) { if (State.CanRemovePanel() is { } w) Say(w, true); else StartCoroutine(Panel(true)); } else StartCoroutine(Panel(false)); break;
                case RigKind.Cable: if (State.CanToggleCable(t.slot, db) is { } c) Say(c, true); else { State[t.slot].cable = !State[t.slot].cable; GameEvents.Play("fis"); Say(State[t.slot].cable ? Loc.F($"{PcState.SlotName(t.slot)} kablosu bağlandı.") : Loc.F($"{PcState.SlotName(t.slot)} kablosu çıkarıldı.")); Done(); } break;
                case RigKind.Part: case RigKind.Cpu: Grab(t); break;
                case RigKind.Tray: GrabTray(t.index); break;
                default: Say(Loc.T("Vidalar için tornavidayı seç."), true); break;
            }
        }
        void Done() { hover = null; View.Refresh(); Changed?.Invoke(); }

        IEnumerator ScrewPanel(RigTarget t)
        {
            Busy = true; bool rem = (State.panelScrews & 1 << t.index) != 0; GameEvents.Play("vida"); yield return View.ScrewAnim(t, rem); int m = Fast ? PcState.PanelMask : 1 << t.index; State.panelScrews = rem ? State.panelScrews & ~m : State.panelScrews | m; Busy = false; Done();
        }
        IEnumerator ScrewPart(RigTarget t)
        {
            Busy = true; var s = State[t.slot]; bool rem = (s.screws & 1 << t.index) != 0; GameEvents.Play("vida"); yield return View.ScrewAnim(t, rem); int m = Fast ? PcState.ScrewMask(t.slot) : 1 << t.index; s.screws = rem ? s.screws & ~m : s.screws | m; Busy = false; Done();
        }
        IEnumerator Panel(bool open)
        {
            Busy = true; GameEvents.Play(open ? "kapak_ac" : "kapak_kapat"); if (open) State.panelOn = false; yield return View.PanelAnim(open); if (!open) { State.panelOn = true; State.panelScrews = 0; Say(Loc.T("Kapak yerinde. Vidalarını sıkmayı unutma.")); } Busy = false; Done();
        }

        // ---------------- Taşıma ----------------
        void Grab(RigTarget t)
        {
            if (State.CanRemove(t.slot, db) is { } w) { Say(w, true); return; } var p = db.Part(State[t.slot].part); var pos = View.PartObject(t.slot).transform.position; heldFrom = t.slot; held = State.Remove(t.slot); GameEvents.Play("cikar"); MakeHeld(p, pos); Done(); if (t.slot == Slot.Cooler && State.oldPaste > .1f) Say(Loc.T("Soğutucu söküldü. Eski termal macunu bezle temizle."));
        }
        /// <summary>Parça listesindeki karttan sürüklemeye başlar.</summary>
        public void PickTray(int i) { if (Busy || held != null) return; if (Powered) { Say(Loc.T("Önce bilgisayarı kapat."), true); return; } if (Tool != Tool.Hand) SetTool(Tool.Hand); GrabTray(i); }
        void GrabTray(int i) { if (i >= State.tray.Count) return; held = State.tray[i]; heldFrom = null; State.tray.RemoveAt(i); var p = db.Part(held.part); GameEvents.Play("cikar"); MakeHeld(p, (View.TrayObject(i) ? View.TrayObject(i).transform.position : st.anchor.position + PcRigView.TrayPos(0)) + Vector3.up); Done(); }

        void MakeHeld(PcPartDef p, Vector3 pos)
        {
            heldGo = PartModels.Build(p).Create(Game.Art, transform, 2); heldGo.transform.position = pos; if (p.category == Category.Fan) heldGo.transform.localRotation = Quaternion.Euler(0, 90, 0); foreach (var s in Candidates(p))
            { var g = PartModels.Build(p).Create(Game.Art, transform, 2); g.transform.position = transform.TransformPoint(View.SlotPos(s, p) + Vector3.up * .1f); g.transform.localRotation = RigLayout.Rotation(s); var m = new Material(Game.Art.ghost); bool ok = State.CanInstall(s, p, db) == null; m.color = ok ? new Color(.3f, 1, .55f, .32f) : new Color(1, .45f, .3f, .16f); ModelUtil.Tint(g, m); g.name = s.ToString(); ghosts.Add(g); }
        }
        IEnumerable<Slot> Candidates(PcPartDef p)
        {
            foreach (Slot s in Enum.GetValues(typeof(Slot))) { if (State.Has(s)) continue; bool fit = s == Slot.Ssd ? p.category is Category.Ssd or Category.Hdd : PcState.CategoryOf(s) == p.category; if (!fit) continue; var mb = State.Part(Slot.Motherboard, db); if (PcState.IsRam(s) && mb && mb.ramSlots < 4 && s is Slot.RamA1 or Slot.RamB1 && mb && mb.ramSlots < 4) continue; yield return s; }
        }

        void DragHeld(Ray ray)
        {
            var p = db.Part(held.part); var plane = new Plane(-st.cam.transform.forward, st.anchor.position + new Vector3(0, 2.4f, -1.9f)); if (plane.Raycast(ray, out float e)) { var w = ray.GetPoint(e); var b = Offset(p); heldGo.transform.position = Vector3.Lerp(heldGo.transform.position, w - b, 1 - Mathf.Exp(-22 * Time.deltaTime)); }
            aim = null; float best = Screen.height * .13f; foreach (var s in Candidates(p)) { Vector2 sp = st.cam.WorldToScreenPoint(View.SlotWorld(s, p)); float d = (sp - GameInput.Pointer).magnitude; if (d < best) { best = d; aim = s; } } foreach (var g in ghosts) g.transform.localScale = Vector3.one * (aim.HasValue && g.name == aim.ToString() ? 1.03f + Mathf.Sin(Time.time * 9) * .015f : 1);
            HoverText = aim.HasValue ? $"{p.Title} → {PcState.SlotName(aim.Value)}" : Loc.F($"{p.Title}: yuvaya sürükle ya da tezgâha bırak"); if (GameInput.ClickHeld) return; Release(p);
        }
        static Vector3 Offset(PcPartDef p) => p.category switch { Category.Gpu => new(p.sizeMm / 200f, -.2f, -.6f), Category.Motherboard => new(1.2f, -1.3f, 0), Category.Cooler => new(0, 0, -.6f), _ => Vector3.zero };

        void Release(PcPartDef p)
        {
            Destroy(heldGo); foreach (var g in ghosts) Destroy(g); ghosts.Clear(); HoverText = null; var part = held; held = null;
            if (aim is { } s)
            {
                if (State.CanInstall(s, p, db) is { } why) { Mistake(why); State.tray.Add(part); }
                else { State.Install(s, part.part); State[s].faulty = part.faulty; bool arm = Game.Upgrades.Has(EquipmentEffect.FastPart) && PcState.ScrewCount(s) > 0; if (arm) State[s].screws = PcState.ScrewMask(s); GameEvents.Play("tak"); Say(arm ? Loc.F($"{PcState.SlotName(s)} montaj koluyla yerine oturdu ve sabitlendi.") : After(s)); Done(); StartCoroutine(View.SeatAnim(s)); return; }
            }
            else { State.tray.Add(part); GameEvents.Play("birak"); } Done();
        }
        string After(Slot s) => PcState.ScrewCount(s) > 0 ? Loc.F($"{PcState.SlotName(s)} yerine oturdu. Vidalarını sık.") + (State.NeedsCable(s, db) ? Loc.T(" Kablosunu da bağla.") : "") : State.NeedsCable(s, db) ? Loc.F($"{PcState.SlotName(s)} takıldı. Kablosunu bağla.") : s == Slot.Cpu ? Loc.T("İşlemci sokete oturdu. Şimdi termal macun sür.") : Loc.F($"{PcState.SlotName(s)} takıldı.");
        public void AddToTray(string partId) { State.tray.Add(new SlotState { part = partId }); Done(); }
        /// <summary>Tezgâhtaki parçayı kaldırır (depoya iade).</summary>
        public SlotState TakeTray(int i) { var p = State.tray[i]; State.tray.RemoveAt(i); Done(); return p; }

        // ---------------- Temizlik ----------------
        void Clean(Ray ray)
        {
            if (Powered) { Say(Loc.T("Çalışan bilgisayar temizlenmez, önce kapat."), true); return; } if (State.panelOn) { if (GameInput.ClickDown) Say(Loc.T("Önce kasa kapağını aç."), true); return; } bool any = false; float skill = 1 + Game.Progress.Skill(SkillId.Cleaning) * .15f;
            foreach (var h in Physics.RaycastAll(ray, 100, 1 << Layers.Thumb).OrderBy(h => h.distance))
            {
                var z = View.dust.Find(d => d.quads.Contains(h.collider.gameObject)); if (z == null || z.Amount <= .01f) continue; bool airy = z.name is "Soğutucu" or "Kasa fanı"; float eff = (Tool == Tool.Air) == airy ? 1 : .4f; if (Tool == Tool.Air && Game.Upgrades.Has(EquipmentEffect.AirCleaner) || Tool == Tool.Brush && Game.Upgrades.Has(EquipmentEffect.CleanBoost)) eff *= 1.7f;
                if (z.Erase(h.textureCoord, (Tool == Tool.Air ? .2f : .14f) * skill, eff * Time.deltaTime * 5.5f)) { any = true; puff.transform.position = h.point; puff.Emit(1); if (z.Amount <= .001f) { Say(Loc.F($"{Loc.T(z.name)} tertemiz!")); GameEvents.Play("temiz"); Changed?.Invoke(); } } break;
            }
            if (any) { if ((loop -= Time.deltaTime) <= 0) { loop = Tool == Tool.Air ? .34f : .22f; GameEvents.Play(Tool == Tool.Air ? "hava" : "firca"); Changed?.Invoke(); Game.Progress.UseSkill(SkillId.Cleaning, .3f); } }
        }
        void MakePuff()
        {
            var g = new GameObject("toz_bulutu"); g.transform.SetParent(transform, false); puff = g.AddComponent<ParticleSystem>(); puff.Stop(); var m = puff.main; m.startLifetime = .7f; m.startSpeed = .9f; m.startSize = new ParticleSystem.MinMaxCurve(.08f, .24f); m.startColor = new Color(.62f, .57f, .5f, .4f); m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = -.03f; m.playOnAwake = false; var em = puff.emission; em.enabled = false; var sh = puff.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = .12f; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Game.Art.dust; var sz = puff.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .5f, 1, 1.6f)); var col = puff.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }); col.color = gr;
        }

        // ---------------- Macun ----------------
        /// <summary>Doğru miktar aralığı; Termal Bakım becerisi genişletir.</summary>
        public static (float min, float max) PasteRange => (.34f - Game.Progress.Skill(SkillId.Thermal) * .015f, .66f + Game.Progress.Skill(SkillId.Thermal) * .03f);
        void PasteWork(RigTarget t)
        {
            if (!t || t.kind != RigKind.Cpu) { if (GameInput.ClickDown) Say(State.Has(Slot.Cooler) ? Loc.T("İşlemciye ulaşmak için soğutucuyu sök.") : State.Has(Slot.Cpu) ? Loc.T("İşlemcinin üzerine gel.") : Loc.T("Önce işlemciyi tak."), true); return; }
            if (Tool == Tool.Cloth)
            {
                if (State.oldPaste <= 0 && State.paste <= 0) { if (GameInput.ClickDown) Say(Loc.T("İşlemci yüzeyi zaten temiz.")); return; } State.paste = Mathf.Max(0, State.paste - Time.deltaTime * 1.5f); State.oldPaste = Mathf.Max(0, State.oldPaste - Time.deltaTime * .75f); if ((loop -= Time.deltaTime) <= 0) { loop = .25f; GameEvents.Play("firca"); } if (State.oldPaste <= 0 && State.paste <= 0) { Say(Loc.T("Eski macun temizlendi. Yenisini sürebilirsin.")); GameEvents.Play("temiz"); Changed?.Invoke(); }
            }
            else
            {
                if (State.oldPaste > .15f) { if (GameInput.ClickDown) Mistake(Loc.T("Önce eski macunu bezle temizle.")); return; } State.paste = Mathf.Min(1.2f, State.paste + Time.deltaTime * .38f); if ((loop -= Time.deltaTime) <= 0) { loop = .3f; GameEvents.Play("macun"); } Game.Progress.UseSkill(SkillId.Thermal, Time.deltaTime * 2);
            }
            View.RefreshPaste();
        }

        // ---------------- Ölçüm ----------------
        void Measure(RigTarget t)
        {
            if (t.kind is not (RigKind.Part or RigKind.Cpu or RigKind.Tray)) { Say(Loc.T("Ölçmek için bir parçaya tıkla.")); return; } if (State.panelOn) { Say(Loc.T("Önce kasa kapağını aç."), true); return; } var s = t.kind == RigKind.Tray ? State.tray[t.index] : State[t.slot]; var p = db.Part(s.part); GameEvents.Play("olcum");
            bool pro = Game.Upgrades.Has(EquipmentEffect.Diagnose), basic = p.category is Category.Psu or Category.Fan; if (!pro && !basic) { Say(Loc.F($"{p.Title}: basit ölçü aleti bu parçayı okuyamıyor. Elektronik test cihazı gerekir.")); return; } Say(s.faulty ? Loc.F($"{p.Title}: ARIZALI. Değerler sınırın dışında.") : s.loose ? Loc.F($"{p.Title}: temas yok, yuvasına tam oturmamış.") : Loc.F($"{p.Title}: sağlam."), false); Game.Progress.UseSkill(SkillId.Diagnosis, 3);
        }

        // ---------------- Güç ----------------
        public TestReport PowerOn() { var r = PcTester.Run(State, db); bool spin = r.post != "GÜÇ YOK"; Powered = spin; View.SetPower(spin); if (spin) GameEvents.Play("pc_acilis"); else GameEvents.Play("hata"); return r; }
        public void PowerOff() { Powered = false; View.SetPower(false); }

        /// <summary>Otomatik kablo düzeni: ekipman varsa tek hamlede, yoksa kısmi.</summary>
        public void TidyCables() { State.cableTidy = Mathf.Min(1, State.cableTidy + (Game.Upgrades.Has(EquipmentEffect.CableManage) ? 1 : .34f)); GameEvents.Play("fis"); Say(State.cableTidy >= 1 ? Loc.T("Kablolar arka bölmede, tertemiz.") : Loc.T("Kablolar biraz toplandı.")); Done(); }
    }
}
