"""Oyun kapakları, posterler, tabela ve zemin dokularını üretir (tamamı özgün, hayalî markalar)."""
import math, random, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
ROOT = Path(__file__).resolve().parent.parent; OUT = ROOT / "Assets/Art/Materials/Textures"; F = "C:/Windows/Fonts/"
S = 512; K = 2; N = S * K
# Türkçe yazı → (İngilizce, İspanyolca). Her dil için ayrı atlas üretilir.
LANG = "tr"
TXT = {
    "PC OYUNU": ("PC GAME", "JUEGO DE PC"), "AKSİYON": ("ACTION", "ACCIÓN"), "MACERA": ("ADVENTURE", "AVENTURA"), "YARIŞ": ("RACING", "CARRERAS"), "SPOR": ("SPORTS", "DEPORTES"), "STRATEJİ": ("STRATEGY", "ESTRATEGIA"), "SİMÜLASYON": ("SIMULATION", "SIMULACIÓN"), "KORKU": ("HORROR", "TERROR"),
    "NEON AVCISI": ("NEON HUNTER",) * 2, "KAYIP VADİ": ("LOST VALLEY",) * 2, "ASFALT RÜZGÂRI": ("ASPHALT WIND",) * 2, "SAHA 27": ("PITCH 27",) * 2, "YILDIZLAR LİGİ": ("LEAGUE OF STARS",) * 2, "KALE VE TAÇ": ("CASTLE & CROWN",) * 2, "ÇİFTLİK GÜNLERİ": ("FARM DAYS",) * 2, "EJDER YEMİNİ": ("WYRM'S OATH",) * 2, "SESSİZ KÖŞK": ("SILENT MANOR",) * 2, "GÖK FİLOSU": ("SKY FLEET",) * 2, "MAVİ PUSULA": ("BLUE COMPASS",) * 2, "TOZ RALLİSİ": ("DUST RALLY",) * 2, "POTA KRALLARI": ("HOOP KINGS",) * 2, "YILDIZ KOLONİSİ": ("STAR COLONY",) * 2, "TATLI DÜKKÂN": ("SWEET SHOP",) * 2, "ORMAN BÜYÜCÜSÜ": ("FOREST MAGE",) * 2, "13. KAPI": ("THE 13TH DOOR",) * 2,
    "TOPLA": ("BUILD", "MONTA"), "KENDİ PC'Nİ KUR": ("BUILD YOUR OWN PC", "MONTA TU PROPIO PC"), "OYUN GECESİ": ("GAME NIGHT", "NOCHE GAMER"), "HER CUMA": ("EVERY FRIDAY", "CADA VIERNES"), "DAHA HIZLI": ("FASTER", "MÁS RÁPIDO"), "HER ZAMAN": ("EVERY TIME", "SIEMPRE"),
    "AÇIK!": ("OPEN!", "¡ABIERTO!"), "Tamir": ("Repairs", "Reparaciones"), "PC toplama": ("Custom PCs", "PC a medida"), "Oyunlar": ("Games", "Juegos"), "buyurun, bakın": ("come on in", "pasen y vean"), "SATILIK": ("FOR SALE", "EN VENTA"), "Mağazanı büyüt": ("Expand your shop", "Amplía tu tienda"), "Yönetim > Geliştirmeler": ("Manage > Upgrades", "Gestión > Mejoras"),
    "RPG": ("RPG",) * 2, "BYTE": ("BYTE",) * 2, "ARCADE": ("ARCADE",) * 2, "RIG & REPAIR": ("RIG & REPAIR",) * 2,
}
def font(n, s): return ImageFont.truetype(F + n, int(s * K))
def rgb(h): return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
def grad(a, b, c=None):
    t = np.linspace(0, 1, N)[:, None]; a, b = np.array(rgb(a)), np.array(rgb(b))
    if c: c = np.array(rgb(c)); r = np.where(t < .55, a + (b - a) * (t / .55), b + (c - b) * ((t - .55) / .45))
    else: r = a + (b - a) * t
    return Image.fromarray(np.repeat(r[:, None, :], N, 1).astype("uint8"))
class Art:
    def __init__(s, *g): s.im = grad(*g); s.d = ImageDraw.Draw(s.im)
    def P(s, pts, c): s.d.polygon([(x * K, y * K) for x, y in pts], fill=rgb(c))
    def E(s, x, y, rx, ry, c): s.d.ellipse([(x - rx) * K, (y - ry) * K, (x + rx) * K, (y + ry) * K], fill=rgb(c))
    def R(s, x, y, w, h, c, r=0): s.d.rounded_rectangle([x * K, y * K, (x + w) * K, (y + h) * K], r * K, fill=rgb(c))
    def L(s, pts, c, w): s.d.line([(x * K, y * K) for x, y in pts], fill=rgb(c), width=int(w * K), joint="curve")
    def glow(s, x, y, r, c, a=.8):
        g = Image.new("L", (N, N), 0); ImageDraw.Draw(g).ellipse([(x - r) * K, (y - r) * K, (x + r) * K, (y + r) * K], fill=int(255 * a)); g = g.filter(ImageFilter.GaussianBlur(r * K * .45)); s.im.paste(Image.new("RGB", (N, N), rgb(c)), (0, 0), g); s.d = ImageDraw.Draw(s.im)
    def T(s, t, y, size, c, f="impact.ttf", sh="000000", x=256, maxw=470):
        if LANG != "tr": t = TXT[t][0 if LANG == "en" else 1]
        ft = font(f, size)
        while ft.getlength(t) > maxw * K: size -= 2; ft = font(f, size)
        if sh: s.d.text((x * K + 4 * K, y * K + 4 * K), t, font=ft, fill=rgb(sh), anchor="mm")
        s.d.text((x * K, y * K), t, font=ft, fill=rgb(c), anchor="mm")
    def done(s): return s.im.resize((S, S), Image.LANCZOS)
def frame(a, genre, c):
    a.R(0, 0, 512, 40, "14171E"); a.T("PC OYUNU", 20, 21, "FFFFFF", "bahnschrift.ttf", None, 70); a.T(genre, 20, 21, c, "bahnschrift.ttf", None, 420); return a.done()
def stars(a, n, seed, ymax=330):
    r = random.Random(seed)
    for _ in range(n): q = r.choice([1, 1, 1.6, 2.4]); a.E(r.randint(0, 512), r.randint(40, ymax), q, q, "FFFFFF")
def skyline(a, y, c, seed, win=None):
    r = random.Random(seed); x = -10
    while x < 520:
        w, h = r.randint(34, 70), r.randint(50, 190); a.R(x, y - h, w, h + 200, c)
        if win:
            for i in range(int(w / 14)):
                for j in range(int(h / 18)):
                    if r.random() < .45: a.R(x + 6 + i * 14, y - h + 8 + j * 18, 6, 9, win)
        x += w + 3
def tree(a, x, y, s, c):
    for i in range(3): a.P([(x - s * (.5 - i * .1), y - i * s * .42), (x + s * (.5 - i * .1), y - i * s * .42), (x, y - s * .75 - i * s * .42)], c)
def covers():
    o = []
    a = Art("1B1033", "7A1F5C", "FF7A3D"); a.glow(256, 250, 130, "FFB35C"); skyline(a, 400, "160C26", 3, "FFC56B"); a.P([(240, 430), (262, 300), (278, 300), (290, 430)], "0B0714"); a.E(270, 284, 17, 19, "0B0714"); a.P([(240, 340), (180, 400), (196, 408), (262, 356)], "0B0714"); a.L([(292, 330), (380, 268)], "7FF2FF", 7); a.T("NEON AVCISI", 105, 84, "FFE9C4"); o.append(frame(a, "AKSİYON", "FF9A5C"))
    a = Art("0E2A3A", "1E6F7A", "F2C46B"); a.glow(380, 200, 70, "FFF1C2"); a.P([(0, 380), (120, 230), (210, 330), (310, 180), (512, 390), (512, 512), (0, 512)], "134A56"); a.P([(310, 180), (270, 240), (310, 226), (340, 250), (358, 236)], "F4F7F8"); a.P([(0, 440), (180, 360), (512, 450), (512, 512), (0, 512)], "0B2C36"); a.E(150, 340, 13, 14, "F28C4B"); a.P([(136, 352), (166, 352), (172, 400), (130, 400)], "F28C4B"); a.T("KAYIP VADİ", 105, 92, "FFF4DA"); o.append(frame(a, "MACERA", "8FE0D0"))
    a = Art("0B1026", "3B2A7A", "F25C8A"); a.E(256, 300, 95, 95, "FFD166"); [a.R(150, 300 + i * 18, 212, 5 + i, "B24A86") for i in range(5)]; a.P([(0, 390), (512, 390), (512, 512), (0, 512)], "171233"); [a.L([(256, 390), (256 + i * 90, 512)], "5CF2E3", 2) for i in range(-6, 7)]; a.P([(130, 440), (165, 398), (340, 398), (382, 440), (392, 476), (120, 476)], "E8374A"); a.P([(180, 402), (330, 402), (348, 432), (164, 432)], "141826"); a.R(136, 448, 44, 12, "FFF6C9", 5); a.R(332, 448, 44, 12, "FFF6C9", 5); a.E(158, 480, 22, 18, "0B0D14"); a.E(354, 480, 22, 18, "0B0D14"); a.T("ASFALT RÜZGÂRI", 105, 80, "FFFFFF"); o.append(frame(a, "YARIŞ", "5CF2E3"))
    a = Art("0F5A3C", "2FA35B", "9BE07A"); [a.P([(i * 86, 512), (i * 86 + 43, 512), (256 + (i * 86 + 43 - 256) * .4, 250), (256 + (i * 86 - 256) * .4, 250)], "38B266") for i in range(6)]; a.glow(256, 330, 110, "FFFFFF", .5); a.E(256, 350, 82, 82, "F8FAFC"); a.P([(256 + 32 * math.cos(math.radians(90 + 72 * i)), 350 - 32 * math.sin(math.radians(90 + 72 * i))) for i in range(5)], "20242C")
    for i in range(5): t = math.radians(90 + 72 * i); a.L([(256 + 32 * math.cos(t), 350 - 32 * math.sin(t)), (256 + 66 * math.cos(t), 350 - 66 * math.sin(t))], "20242C", 5); a.P([(256 + r * math.cos(t + q), 350 - r * math.sin(t + q)) for r, q in ((58, -.22), (78, -.28), (80, .28), (58, .22))], "20242C")
    a.T("SAHA 27", 110, 112, "FFFFFF"); a.T("YILDIZLAR LİGİ", 185, 34, "FFE27A", "bahnschrift.ttf"); o.append(frame(a, "SPOR", "9BE07A"))
    a = Art("3A2412", "A8642A", "F2D08A"); a.P([(0, 512), (0, 360), (150, 300), (330, 350), (512, 290), (512, 512)], "6B3F1D"); a.R(180, 260, 152, 170, "D9C39A"); [a.R(172 + i * 36, 238, 24, 30, "D9C39A") for i in range(5)]; a.R(130, 220, 56, 210, "C7AE80"); a.R(326, 220, 56, 210, "C7AE80"); a.P([(122, 222), (194, 222), (158, 168)], "B5402F"); a.P([(318, 222), (390, 222), (354, 168)], "B5402F"); a.R(230, 350, 52, 80, "4A2C17", 24); a.T("KALE VE TAÇ", 105, 88, "FFF1CF"); o.append(frame(a, "STRATEJİ", "F2C46B"))
    a = Art("8FD3F0", "CFEFF5", "FBE8B0"); a.E(410, 130, 42, 42, "FFD95C"); a.P([(0, 512), (0, 370), (256, 330), (512, 380), (512, 512)], "7CBF5A"); [a.P([(i * 70 - 20, 512), (i * 70 + 14, 512), (200 + i * 16, 372), (192 + i * 16, 372)], "5C9A3E") for i in range(8)]; a.R(120, 290, 130, 96, "D9534A"); a.P([(106, 292), (264, 292), (185, 230)], "8C2F2A"); a.R(168, 330, 36, 56, "F7EFE0"); a.R(300, 340, 100, 46, "2F8F5B", 8); a.R(350, 304, 42, 42, "2F8F5B", 6); a.R(356, 310, 28, 24, "CFEFF5"); a.E(320, 392, 20, 20, "22262E"); a.E(384, 386, 28, 28, "22262E"); a.T("ÇİFTLİK GÜNLERİ", 110, 78, "2F5E33", "impact.ttf", "FFFFFF"); o.append(frame(a, "SİMÜLASYON", "BDE58A"))
    a = Art("150F2E", "3E2B73", "7A4FB0"); stars(a, 70, 4); a.glow(256, 300, 120, "B58CFF", .7); a.P([(256, 170), (272, 200), (272, 390), (240, 390), (240, 200)], "E9F1FF"); a.P([(256, 170), (256, 390), (240, 390), (240, 200)], "B9C7E8"); a.R(200, 388, 112, 18, "F2C14E", 8); a.R(246, 404, 20, 52, "6B3F1D"); a.E(256, 462, 16, 16, "F2C14E"); a.T("EJDER YEMİNİ", 105, 84, "FFE9A8"); o.append(frame(a, "RPG", "C9A2FF"))
    a = Art("05070A", "142026", "2F4A46"); a.glow(256, 250, 80, "C9E8C2", .55); a.E(256, 240, 44, 44, "E6F2D8"); [tree(a, x, 470, s, "05080A") for x, s in ((40, 190), (130, 150), (400, 160), (480, 210))]; a.R(206, 330, 100, 120, "080B0E"); a.P([(192, 334), (320, 334), (256, 268)], "080B0E"); a.R(232, 360, 18, 26, "F2B33D"); a.R(264, 360, 18, 26, "F2B33D"); a.T("SESSİZ KÖŞK", 110, 88, "D8E6D0", "georgiab.ttf"); o.append(frame(a, "KORKU", "9FC7A8"))
    a = Art("0A1B3F", "155A9C", "6FD0F2"); a.P([(190, 430), (236, 210), (256, 170), (276, 210), (322, 430)], "E9EEF5"); a.P([(190, 430), (150, 460), (210, 400)], "D6493F"); a.P([(322, 430), (362, 460), (302, 400)], "D6493F"); a.E(256, 272, 20, 20, "1E6FB0"); a.glow(256, 462, 46, "FFB03D", 1); a.P([(228, 432), (284, 432), (256, 505)], "FF8A3D"); a.T("GÖK FİLOSU", 105, 92, "FFFFFF"); o.append(frame(a, "AKSİYON", "6FD0F2"))
    a = Art("083344", "0E7490", "FDE68A"); [a.L([(x, 300 + 10 * math.sin(x / 26 + j)) for x in range(0, 513, 8)] if False else [(x, 330 + j * 34 + 9 * math.sin(x / 26 + j)) for x in range(0, 513, 8)], "BDEBF2", 4) for j in range(5)]; a.P([(130, 340), (390, 340), (350, 400), (170, 400)], "7A4526"); a.R(252, 190, 8, 150, "4A2C17"); a.P([(262, 200), (262, 322), (370, 322)], "FFF6E0"); a.P([(248, 220), (248, 322), (166, 322)], "F28C4B"); a.T("MAVİ PUSULA", 110, 88, "FFF6DA"); o.append(frame(a, "MACERA", "FDE68A"))
    a = Art("F2994A", "F2C94C", "7A4B2A"); a.E(380, 170, 40, 40, "FFF3C9"); a.P([(0, 420), (140, 340), (300, 420), (512, 330), (512, 512), (0, 512)], "8A4A25"); a.P([(120, 380), (150, 330), (290, 320), (350, 366), (350, 400), (120, 400)], "2E6FB5"); a.R(178, 332, 80, 32, "1B2430", 6); a.E(166, 408, 36, 36, "1B1E24"); a.E(166, 408, 15, 15, "B9BEC6"); a.E(316, 408, 36, 36, "1B1E24"); a.E(316, 408, 15, 15, "B9BEC6"); a.T("TOZ RALLİSİ", 105, 92, "3A1D0C", "impact.ttf", "FFE2A6"); o.append(frame(a, "YARIŞ", "FFD166"))
    a = Art("4A1D7A", "B0368A", "FF9F5C"); a.E(256, 336, 96, 96, "E8833A"); a.L([(160, 336), (352, 336)], "4A2410", 5); a.L([(256, 240), (256, 432)], "4A2410", 5); a.d.arc([90 * K, 250 * K, 210 * K, 422 * K], -68, 68, fill=rgb("4A2410"), width=5 * K); a.d.arc([302 * K, 250 * K, 422 * K, 422 * K], 112, 248, fill=rgb("4A2410"), width=5 * K); a.T("POTA KRALLARI", 110, 82, "FFF1D6"); o.append(frame(a, "SPOR", "FFB37A"))
    a = Art("060B1A", "13284F", "2B5C8C"); stars(a, 110, 9, 480); a.E(170, 340, 88, 88, "C65F3E"); a.E(144, 316, 22, 16, "A64B2F"); a.E(200, 372, 28, 18, "A64B2F"); a.E(380, 230, 46, 46, "7FC7D9"); a.d.ellipse([300 * K, 212 * K, 460 * K, 250 * K], outline=rgb("F2D08A"), width=5 * K); [a.P([(x, y), (x + 34, y + 8), (x, y + 16), (x + 9, y + 8)], "E9EEF5") for x, y in ((250, 330), (290, 360), (246, 392))]; a.T("YILDIZ KOLONİSİ", 105, 76, "E8F4FF"); o.append(frame(a, "STRATEJİ", "7FC7D9"))
    a = Art("F7D9C4", "F2A9B8", "8E7CC3"); a.R(120, 250, 272, 190, "FFF7EC", 10); a.R(120, 250, 272, 56, "E2685C", 10); [a.R(120 + i * 68, 250, 34, 60, "FFF7EC") for i in range(4)]; a.R(150, 340, 90, 100, "7A4B3A", 6); a.R(268, 336, 96, 60, "BDE4F2", 6); a.E(300, 370, 13, 13, "C98A4B"); a.E(334, 370, 13, 13, "8C5A34"); a.T("TATLI DÜKKÂN", 115, 86, "7A2E48", "impact.ttf", "FFFFFF"); o.append(frame(a, "SİMÜLASYON", "FFC2CF"))
    a = Art("0D2B26", "1F6B52", "D8E27A"); [tree(a, x, 430, s, c) for x, s, c in ((60, 170, "12463A"), (150, 210, "0E382F"), (370, 210, "0E382F"), (460, 170, "12463A"))]; a.glow(256, 330, 90, "FFF7A8", .7); a.P([(226, 440), (236, 330), (276, 330), (286, 440)], "2A1B3F"); a.P([(222, 336), (290, 336), (256, 250)], "4B2F7A"); a.E(256, 330, 15, 14, "F2CBA0"); a.R(300, 270, 6, 170, "6B3F1D"); a.E(303, 262, 13, 13, "7FF2D0"); a.T("ORMAN BÜYÜCÜSÜ", 105, 74, "FFF9D6"); o.append(frame(a, "RPG", "D8E27A"))
    a = Art("0A0505", "3A0D12", "7A1A1A"); a.glow(256, 300, 110, "D6493F", .6); a.R(196, 180, 120, 260, "120808", 6); a.R(206, 190, 100, 250, "1F0E0E", 4); a.P([(206, 190), (258, 204), (258, 440), (206, 440)], "2B1212"); a.E(286, 310, 7, 4, "FFD27A"); a.E(268, 310, 7, 4, "FFD27A"); a.T("13. KAPI", 112, 108, "F2D6CF", "georgiab.ttf"); o.append(frame(a, "KORKU", "E8837A"))
    return o
def posters():
    o = []
    a = Art("12343B", "2BB3A3", "F2E3B3"); a.T("TOPLA", 130, 130, "FFFFFF"); a.R(150, 220, 212, 190, "1E2430", 18); a.R(168, 238, 176, 154, "2E3A4E", 8); [a.E(210 + i * 92, 315, 34, 34, "F28C4B") for i in range(2)]; [a.E(210 + i * 92, 315, 12, 12, "1E2430") for i in range(2)]; a.T("KENDİ PC'Nİ KUR", 455, 46, "1E2430", "bahnschrift.ttf", None); o.append(a.done())
    a = Art("F7C59F", "EF6F6C", "5B2A6F"); a.E(256, 250, 120, 120, "FFE9B8"); a.R(160, 260, 192, 86, "20242C", 40); a.E(200, 330, 40, 46, "20242C"); a.E(312, 330, 40, 46, "20242C"); a.R(196, 282, 14, 40, "FFFFFF", 3); a.R(183, 295, 40, 14, "FFFFFF", 3); a.E(306, 288, 9, 9, "F2C14E"); a.E(328, 304, 9, 9, "2BB3A3"); a.T("OYUN GECESİ", 90, 80, "FFFFFF"); a.T("HER CUMA", 450, 52, "FFE9B8", "bahnschrift.ttf"); o.append(a.done())
    a = Art("16213E", "3B5BA5", "9AD1F2"); [a.R(76 + i * 62, 360 - h, 46, h, c, 6) for i, (h, c) in enumerate(((70, "2BB3A3"), (110, "4CC29A"), (150, "F2C14E"), (200, "F28C4B"), (240, "EF6F6C"), (170, "B58CFF")))]; a.T("DAHA HIZLI", 430, 70, "FFFFFF"); a.T("HER ZAMAN", 485, 36, "D6ECFA", "bahnschrift.ttf", None); o.append(a.done())
    a = Art("1A0F2E", "5B1E7A", "F25CA2"); [a.L([(0, 330 + i * i * 7), (512, 330 + i * i * 7)], "FF9AD5", 2) for i in range(6)]; [a.L([(256, 330), (256 + i * 110, 512)], "FF9AD5", 2) for i in range(-5, 6)]; a.E(256, 240, 90, 90, "FFD166"); a.T("BYTE", 120, 130, "7FF2FF"); a.T("ARCADE", 405, 104, "FFFFFF"); o.append(a.done())
    a = Art("232A36", "232A36"); a.R(22, 22, 468, 468, "F8F4EB", 26); a.T("AÇIK!", 120, 120, "1F9E90", "impact.ttf", None, 256, 420); a.T("Tamir", 220, 52, "232A36", "segoeuib.ttf", None); a.T("PC toplama", 290, 52, "232A36", "segoeuib.ttf", None); a.T("Oyunlar", 360, 52, "232A36", "segoeuib.ttf", None); a.T("buyurun, bakın", 440, 38, "E8833A", "segoeprb.ttf", None); o.append(a.done())
    a = Art("E8833A", "D9652B"); a.R(26, 26, 460, 460, "FFF6E6", 20); a.T("SATILIK", 190, 118, "D6493F", "impact.ttf", None); a.T("Mağazanı büyüt", 300, 50, "232A36", "segoeuib.ttf", None); a.T("Yönetim > Geliştirmeler", 375, 34, "6F747E", "segoeuib.ttf", None); o.append(a.done())
    a = Art("1E2430", "1E2430"); a.T("RIG & REPAIR", 256, 92, "FFFFFF", "bahnschrift.ttf", None, 256, 490); o.append(a.done())
    return o
def atlas():
    cells = covers() + posters(); assert len(cells) == 23, len(cells); im = Image.new("RGB", (S * 5, S * 5), (30, 36, 48))
    for i, c in enumerate(cells): im.paste(c, ((i % 5) * S, (4 - i // 5) * S))   # Unity'de v aşağıdan yukarı
    im.save(OUT / f"baskilar_{LANG}.png", optimize=True)
def noise(n, scale, seed):
    r = np.random.default_rng(seed); g = r.random((scale, scale)); im = Image.fromarray((np.pad(g, 1, mode="wrap") * 255).astype("uint8")); return np.asarray(im.resize((n + 2 * n // scale,) * 2, Image.BICUBIC).crop((n // scale, n // scale, n // scale + n, n // scale + n)), float) / 255
def floors():
    n = 1024; r = random.Random(5); base = np.zeros((n, n, 3)); rows = 8; h = n // rows
    for j in range(rows):
        off = r.randint(0, 3) * 128; cuts = sorted({(off + k * 512) % n for k in range(2)}); segs = [(cuts[0], cuts[1]), (cuts[1], cuts[0] + n)]
        for a, b in segs:
            t = r.uniform(-.055, .055); col = np.array([.80 + t, .63 + t * .9, .44 + t * .7]); xs = np.arange(a, b) % n; grain = np.sin(np.linspace(0, r.uniform(20, 34), h) + r.random() * 6)[:, None] * .014; wob = np.cumsum(np.random.default_rng(j * 9 + a).normal(0, .0016, b - a))[None, :]; wob -= wob.mean(); base[j * h:(j + 1) * h, xs] = (col[None, None, :] * (1 + (grain + wob)[..., None])); base[j * h:(j + 1) * h, [a % n, (a + 1) % n]] *= .8
        base[j * h:j * h + 2] *= .78
    Image.fromarray((np.clip(base * (1 + (noise(n, 128, 2)[..., None] - .5) * .04), 0, 1) * 255).astype("uint8")).save(OUT / "zemin_parke.png")
    t = np.ones((n, n, 3)) * np.array([.90, .89, .86]); m = n // 4
    for i in range(4):
        for j in range(4): t[i * m:(i + 1) * m, j * m:(j + 1) * m] *= 1 + r.uniform(-.022, .022)
        t[(np.arange(n) % m) < 5] = [.74, .72, .69]; t[:, (np.arange(n) % m) < 5] = [.74, .72, .69]
    Image.fromarray((np.clip(t * (1 + (noise(n, 16, 3)[..., None] - .5) * .035), 0, 1) * 255).astype("uint8")).save(OUT / "zemin_seramik.png")
    c = np.ones((n, n, 3)); m = n // 2
    for i in range(2):
        for j in range(2): c[i * m:(i + 1) * m, j * m:(j + 1) * m] = [.36, .43, .52] if (i + j) % 2 else [.41, .48, .57]
    ns = np.random.default_rng(8).random((n, n))[..., None]; Image.fromarray((np.clip(c * (.86 + ns * .28), 0, 1) * 255).astype("uint8")).save(OUT / "zemin_hali.png")
    b = np.ones((n, n, 3)) * np.array([.66, .67, .68]) * (1 + ((noise(n, 8, 1) - .5) * .16 + (noise(n, 32, 7) - .5) * .07)[..., None]); Image.fromarray((np.clip(b, 0, 1) * 255).astype("uint8")).save(OUT / "zemin_beton.png")
def screen():
    a = Art("0F2A4A", "1F6F8F", "F2A65C"); a.P([(0, 512), (0, 340), (140, 240), (260, 330), (380, 210), (512, 330), (512, 512)], "123A52"); a.P([(0, 512), (0, 420), (200, 350), (512, 440), (512, 512)], "0B2536"); a.E(390, 150, 36, 36, "FFE9B8"); a.R(0, 474, 512, 38, "10161F"); [a.R(190 + i * 28, 482, 20, 22, c, 5) for i, c in enumerate(("2BB3A3", "F28C4B", "F2C14E", "5C8FD6", "EF6F6C"))]; [a.R(20, 30 + i * 62, 34, 34, c, 8) for i, c in enumerate(("F2C14E", "2BB3A3", "EF6F6C"))]; a.done().save(OUT / "ekran.png")
OUT.mkdir(parents=True, exist_ok=True)
for LANG in ("en", "tr", "es"): atlas()
floors(); screen(); print("tamam")
