using System;
using System.Collections.Generic;

namespace RigRepair
{
    public enum Slot { Motherboard, Cpu, Cooler, RamA1, RamA2, RamB1, RamB2, Ssd, Psu, Gpu, FanFront, FanRear }

    [Serializable] public class SlotState
    {
        public Slot slot; public string part = ""; public bool faulty, loose, cable; public int screws;
        public bool Filled => !string.IsNullOrEmpty(part);
    }

    /// <summary>
    /// Bir bilgisayarın fiziksel durumu. Tamir ve toplama ekranları aynı modeli kullanır;
    /// işlem kuralları burada, görsel karşılığı PcRig'dedir.
    /// </summary>
    [Serializable] public class PcState
    {
        public string caseId = ""; public bool panelOn; public int panelScrews;
        public List<SlotState> slots = new();
        public float oldPaste, paste;
        public float dustBoard, dustCooler, dustFan, dustGpu;
        public List<string> malware = new(); public bool driversOld;
        public float cableTidy; public int mistakes;
        /// <summary>Tezgâhta duran, takılı olmayan parçalar.</summary>
        public List<SlotState> tray = new();

        public const int PanelScrewCount = 2;
        public const int PanelMask = (1 << PanelScrewCount) - 1;

        public static PcState Empty(string caseId)
        {
            var s = new PcState { caseId = caseId };
            foreach (Slot x in Enum.GetValues(typeof(Slot))) s.slots.Add(new SlotState { slot = x });
            return s;
        }

        public SlotState this[Slot s] => slots[(int)s];
        public bool Has(Slot s) => slots[(int)s].Filled;
        public PcPartDef Part(Slot s, GameDatabase db) => db.Part(slots[(int)s].part);

        public static int ScrewCount(Slot s) => s switch
        {
            Slot.Motherboard or Slot.Cooler => 4, Slot.Psu => 2, Slot.Ssd or Slot.Gpu => 1, _ => 0
        };
        public static int ScrewMask(Slot s) => (1 << ScrewCount(s)) - 1;
        public static bool IsRam(Slot s) => s >= Slot.RamA1 && s <= Slot.RamB2;
        public static bool IsFan(Slot s) => s is Slot.FanFront or Slot.FanRear;
        public bool Screwed(Slot s) => this[s].screws == ScrewMask(s);
        public bool PanelFastened => panelOn && panelScrews == PanelMask;

        public static Category CategoryOf(Slot s) => s switch
        {
            Slot.Motherboard => Category.Motherboard, Slot.Cpu => Category.Cpu, Slot.Cooler => Category.Cooler,
            Slot.Ssd => Category.Ssd, Slot.Psu => Category.Psu, Slot.Gpu => Category.Gpu,
            Slot.FanFront or Slot.FanRear => Category.Fan, _ => Category.Ram
        };

        public static string SlotName(Slot s) => s switch
        {
            Slot.Motherboard => Loc.T("Anakart"), Slot.Cpu => Loc.T("İşlemci"), Slot.Cooler => Loc.T("Soğutucu"), Slot.Ssd => Loc.T("Disk"), Slot.Psu => Loc.T("Güç kaynağı"),
            Slot.Gpu => Loc.T("Ekran kartı"), Slot.FanFront => Loc.T("Ön fan"), Slot.FanRear => Loc.T("Arka fan"), _ => Loc.T("RAM ") + s.ToString().Substring(3)
        };

        /// <summary>Slotta bağlanması gereken bir kablo var mı?</summary>
        public bool NeedsCable(Slot s, GameDatabase db)
        {
            if (!Has(s)) return false;
            return s switch
            {
                Slot.Motherboard or Slot.Cooler or Slot.FanFront or Slot.FanRear => true,
                Slot.Gpu => Part(s, db).watts > 75,
                _ => false
            };
        }

        public IEnumerable<Slot> RamSlots()
        {
            yield return Slot.RamA1; yield return Slot.RamA2; yield return Slot.RamB1; yield return Slot.RamB2;
        }
        public int RamCount() { int n = 0; foreach (var r in RamSlots()) if (Has(r)) n++; return n; }

        // ---- İşlem kuralları: null = olur, değilse oyuncuya gösterilecek açıklama ----

        public string CanRemovePanel() => !panelOn ? Loc.T("Kapak zaten açık.") : panelScrews != 0 ? Loc.T("Önce kapağın vidalarını sök.") : null;

        public string CanTouchInside() => panelOn ? Loc.T("Önce kasa kapağını aç.") : null;

        public static bool OnMotherboard(Slot s) => s is Slot.Cpu or Slot.Cooler or Slot.Ssd or Slot.Gpu || IsRam(s);
        /// <summary>Büyük anakartlarda M.2 yuvası ekran kartının altında kalır.</summary>
        string UnderGpu(Slot s, PcPartDef p, GameDatabase db) => s == Slot.Ssd && Has(Slot.Gpu) && p != null && p.category == Category.Ssd && Part(Slot.Motherboard, db) is { } mb && mb.formFactor != FormFactor.ITX ? Loc.T("M.2 yuvası ekran kartının altında. Önce ekran kartını çıkar.") : null;

        public string CanScrew(Slot s, GameDatabase db)
        {
            if (CanTouchInside() is { } m) return m;
            if (UnderGpu(s, Part(s, db), db) is { } u) return u;
            return Has(s) ? null : Loc.T("Bu yuvada parça yok.");
        }

        public string CanToggleCable(Slot s, GameDatabase db)
        {
            if (CanTouchInside() is { } m) return m;
            if (!NeedsCable(s, db)) return Loc.T("Bu parçanın kablosu yok.");
            if (!this[s].cable && s is Slot.Motherboard or Slot.Gpu && !this[s].cable && !Has(Slot.Psu)) return Loc.T("Önce güç kaynağını tak.");
            if (!this[s].cable && s is Slot.Cooler or Slot.FanFront or Slot.FanRear && !this[s].cable && !Has(Slot.Motherboard)) return Loc.T("Önce anakartı tak.");
            return null;
        }

        public string CanRemove(Slot s, GameDatabase db)
        {
            if (CanTouchInside() is { } m) return m;
            var st = this[s];
            if (!st.Filled) return Loc.T("Bu yuva boş.");
            if (UnderGpu(s, Part(s, db), db) is { } u) return u;
            if (st.cable && NeedsCable(s, db)) return s == Slot.Gpu ? Loc.T("Önce ekran kartının güç kablosunu çıkar.") : Loc.T("Önce kablosunu çıkar.");
            if (st.screws != 0) return Loc.T("Önce vidalarını sök.");
            if (s == Slot.Cpu && Has(Slot.Cooler)) return Loc.T("Önce soğutucuyu sök.");
            if (s == Slot.Psu && (this[Slot.Motherboard].cable || this[Slot.Gpu].cable)) return Loc.T("Önce güç kablolarını çıkar (anakart ve ekran kartı).");
            if (s == Slot.Motherboard)
                foreach (var o in slots)
                    if (o.Filled && o.slot is not (Slot.Motherboard or Slot.Psu or Slot.FanFront or Slot.FanRear)) return Loc.T("Önce anakartın üzerindeki parçaları sök.");
            return null;
        }

        public string CanInstall(Slot s, PcPartDef p, GameDatabase db)
        {
            if (CanTouchInside() is { } m) return m;
            if (p == null) return Loc.T("Parça bulunamadı.");
            if (Has(s)) return Loc.T("Bu yuva dolu.");
            bool diskOk = s == Slot.Ssd && p.category is Category.Ssd or Category.Hdd;
            if (!(s == Slot.Ssd ? diskOk : p.category == CategoryOf(s))) return Loc.F($"{CategoryInfo.Name(p.category)} buraya takılmaz.");
            var mb = Part(Slot.Motherboard, db); var cs = db.Part(caseId); var cpu = Part(Slot.Cpu, db);
            switch (s)
            {
                case Slot.Motherboard: return Compatibility.CaseBoard(cs, p);
                case Slot.Psu: return null;
                case Slot.FanFront: case Slot.FanRear:
                    return cs != null && cs.fanSlots < (s == Slot.FanFront ? 2 : 1) ? Loc.T("Kasada bu fan için yer yok.") : null;
            }
            if (mb == null) return Loc.T("Önce anakartı kasaya tak.");
            if (UnderGpu(s, p, db) is { } u) return u;
            if (IsRam(s))
            {
                if (mb.ramSlots < 4 && s is Slot.RamA1 or Slot.RamB1 && mb.ramSlots < 4) return Loc.T("Bu anakartta o yuva yok.");
                if (Compatibility.BoardRam(mb, p) is { } r) return r;
                if (s is not Slot.RamA2 && !Has(Slot.RamA2)) return Loc.T("Yanlış yuva! İlk RAM işlemciden sayınca 2. yuvaya (A2) takılmalı.");
                if (s is Slot.RamA1 or Slot.RamB1 && !Has(Slot.RamB2)) return Loc.T("Yanlış yuva! Çift kanal için ikinci RAM B2 yuvasına takılmalı.");
                return null;
            }
            switch (s)
            {
                case Slot.Cpu: return Has(Slot.Cooler) ? Loc.T("Önce soğutucuyu sök.") : Compatibility.BoardCpu(mb, p);
                case Slot.Cooler:
                    if (cpu == null) return Loc.T("Önce işlemciyi tak.");
                    if (oldPaste > .15f) return Loc.T("Eski termal macunu temizlemeden soğutucu takılmaz.");
                    return Compatibility.CpuCooler(cpu, p) ?? Compatibility.CaseCooler(cs, p);
                case Slot.Gpu: return Compatibility.CaseGpu(cs, p);
            }
            return null;
        }

        public void Install(Slot s, string partId)
        {
            var st = this[s]; st.part = partId; st.faulty = st.loose = st.cable = false; st.screws = 0;
            if (s == Slot.Gpu) dustGpu = 0;
            if (IsFan(s)) dustFan = 0;
            if (s == Slot.Cooler) dustCooler = Math.Min(dustCooler, .1f);
            if (s == Slot.Cpu) { oldPaste = 0; paste = 0; }
        }

        /// <summary>Aynı parçayı sök-tak yaparken arıza bilgisi korunur.</summary>
        public SlotState Remove(Slot s)
        {
            var st = this[s];
            var copy = new SlotState { slot = s, part = st.part, faulty = st.faulty };
            st.part = ""; st.faulty = st.loose = st.cable = false; st.screws = 0;
            if (s == Slot.Cooler && paste > 0) { oldPaste = Math.Max(oldPaste, .8f); paste = 0; }
            return copy;
        }

        public void AssembleAll(GameDatabase db)
        {
            foreach (var st in slots) if (st.Filled) { st.screws = ScrewMask(st.slot); st.cable = NeedsCable(st.slot, db); }
            panelOn = true; panelScrews = PanelMask;
        }
    }
}
